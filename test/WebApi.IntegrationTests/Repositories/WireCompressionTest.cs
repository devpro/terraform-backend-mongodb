using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using AwesomeAssertions;
using Devpro.TerraformBackend.WebApi.IntegrationTests.Hosting;
using Microsoft.AspNetCore.Hosting;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Compression;
using MongoDB.Driver.Core.Configuration;
using Xunit;

namespace Devpro.TerraformBackend.WebApi.IntegrationTests.Repositories;

/// <summary>
/// Covers zlib wire compression, the one path of the driver that reaches SharpCompress,
/// whose version is pinned above the one the driver is released with.
/// </summary>
[Trait("Category", "IntegrationTests")]
public class WireCompressionTest(TestWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task StateResource_CreateThenGetOverZlib_ReturnsTheStateUnchanged()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var name = UniqueStateName();
        TrackState(TestCredentials.Tenant, name);
        var connectionString = new MongoUrlBuilder(IntegrationTestDatabase.ConnectionString)
        {
            Compressors = [new CompressorConfiguration(CompressorType.Zlib)]
        }.ToMongoUrl().Url;
        var client = CreateClient(isAuthorizationNeeded: true,
            builderConfiguration: builder => builder.UseSetting("DatabaseSettings:ConnectionString", connectionString));
        // builds a payload large and varied enough to span several deflate blocks without collapsing into one
        var payload = string.Concat(Enumerable.Range(0, 20_000).Select(i => $"value-{i * 7919L % 100_003};"));
        var state = new { version = 4, terraform_version = "1.9.0", serial = 1, lineage = name, outputs = new { payload }, resources = Array.Empty<object>() };
        var before = await ReadZlibBytesAsync();

        // Act
        var created = await client.PostAsync($"/{TestCredentials.Tenant}/state/{name}", Serialize(state), cancellationToken);
        var found = await client.GetAsync($"/{TestCredentials.Tenant}/state/{name}", cancellationToken);

        // Assert
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        found.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = BsonDocument.Parse(await found.Content.ReadAsStringAsync(cancellationToken));
        content["outputs"]["payload"].AsString.Should().Be(payload);

        // checks server compression counters, because a server that refuses zlib still passes the round trip uncompressed
        var after = await ReadZlibBytesAsync();
        (after.Received - before.Received).Should().BeGreaterThan(payload.Length, "the state is sent compressed");
        (after.Sent - before.Sent).Should().BeGreaterThan(payload.Length, "the state is read back compressed");
    }

    /// <summary>
    /// The uncompressed sizes the server counted, read over a connection that does not compress.
    /// </summary>
    private static async Task<(long Received, long Sent)> ReadZlibBytesAsync()
    {
        var admin = new MongoClient(IntegrationTestDatabase.ConnectionString).GetDatabase("admin");
        var status = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("serverStatus", 1),
            cancellationToken: TestContext.Current.CancellationToken);
        var zlib = status["network"]["compression"]["zlib"];
        return (zlib["decompressor"]["bytesOut"].ToInt64(), zlib["compressor"]["bytesIn"].ToInt64());
    }
}
