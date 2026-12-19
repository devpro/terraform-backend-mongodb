using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Devpro.TerraformBackend.Domain.Repositories;
using Devpro.TerraformBackend.WebApi.IntegrationTests.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Devpro.TerraformBackend.WebApi.IntegrationTests.Repositories;

[Trait("Category", "IntegrationTests")]
public class StateLockRepositoryTest(TestWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string Tenant = TestCredentials.Tenant;

    [Fact]
    public async Task StateLockRepository_CreateOnAlreadyLockedState_ReturnsNull()
    {
        // Arrange
        var name = UniqueStateName();
        var firstLock = StateLockFaker.Generate();
        firstLock.Tenant = Tenant;
        firstLock.Name = name;
        var secondLock = StateLockFaker.Generate();
        secondLock.Tenant = Tenant;
        secondLock.Name = name;
        // tracks cleanup up front, so a failure before the delete assertion does not leave a lock holding the unique index
        TrackState(Tenant, name);

        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IStateLockRepository>();

        // Act & Assert
        var created = await repository.CreateAsync(firstLock, TestContext.Current.CancellationToken);
        created.Should().NotBeNull();

        // simulates a concurrent run winning the race between the controller's lock check and the insert
        var conflicting = await repository.CreateAsync(secondLock, TestContext.Current.CancellationToken);
        conflicting.Should().BeNull();

        var deleted = await repository.DeleteAsync(firstLock, TestContext.Current.CancellationToken);
        deleted.Should().BeTrue();
    }

    /// <summary>
    /// Runs concurrent lock inserts against the same state to verify the unique index closes the check-then-insert race.
    /// <para>
    /// <see cref="Devpro.TerraformBackend.Infrastructure.MongoDb.Repositories.StateLockRepository.CreateAsync"/> inserts first
    /// and maps the duplicate-key error, rather than checking for an existing lock and inserting as two separate steps.
    /// A check-then-insert bug shows up only under real concurrency, never when calls happen one after another.
    /// </para>
    /// </summary>
    [Fact]
    public async Task StateLockRepository_ConcurrentCreate_OnlyOneWins()
    {
        // Arrange
        var name = UniqueStateName();
        var locks = Enumerable.Range(0, 8)
            .Select(_ =>
            {
                var stateLock = StateLockFaker.Generate();
                stateLock.Tenant = Tenant;
                stateLock.Name = name;
                return stateLock;
            })
            .ToList();
        // tracks cleanup up front, so a partial failure in the race does not leave a lock holding the unique index
        TrackState(Tenant, name);

        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IStateLockRepository>();

        // Act: races every insert against the same {tenant, name} unique index at once
        var results = await Task.WhenAll(locks.Select(stateLock => repository.CreateAsync(stateLock, TestContext.Current.CancellationToken)));

        // Assert
        results.Count(result => result != null).Should().Be(1, "exactly one concurrent run must win the lock");
        var winner = results.Single(result => result != null)!;

        var stored = await repository.FindOneAsync(Tenant, name, TestContext.Current.CancellationToken);
        stored.Should().NotBeNull();
        stored!.Id.Should().Be(winner.Id);

        var deleted = await repository.DeleteAsync(winner, TestContext.Current.CancellationToken);
        deleted.Should().BeTrue();
    }
}
