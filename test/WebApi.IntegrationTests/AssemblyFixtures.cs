using Devpro.TerraformBackend.WebApi.IntegrationTests.Hosting;
using Xunit;

// seeds the suite's database once at assembly level, so it runs before any test class builds a host
// and verifies no leaks after the last factory disposes
[assembly: AssemblyFixture(typeof(TestDatabaseFixture))]
