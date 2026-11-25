using System.Net;
using System.Threading.Tasks;
using AwesomeAssertions;
using Devpro.TerraformBackend.WebApi.IntegrationTests.Hosting;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Devpro.TerraformBackend.WebApi.IntegrationTests.Resources;

[Trait("Category", "IntegrationTests")]
public class ScalarResourceTest(TestWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    [Trait("Mode", "Readonly")]
    public async Task ScalarResource_Get_ReturnsOk()
    {
        // Arrange
        var client = CreateClient();

        // Act
        var response = await client.GetAsync("/scalar", TestContext.Current.CancellationToken);

        // Assert
        await CheckResponseAndGetContentAsync(response, HttpStatusCode.OK, "text/html",
            cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    [Trait("Mode", "Readonly")]
    public async Task ScalarResource_Get_CarriesTheConfigurationOfTheApi()
    {
        // Arrange
        var client = CreateClient();

        // Act
        var content = await client.GetStringAsync("/scalar", TestContext.Current.CancellationToken);

        // Assert
        content.Should().Contain("<title>Terraform MongoDB Backend API</title>")
            .And.Contain("openapi/v1.json")
            .And.Contain("\"preferredSecurityScheme\":[\"basic\"]")
            .And.Contain("\"theme\":\"kepler\"")
            .And.Contain("\"targetKey\":\"csharp\",\"clientKey\":\"httpclient\"");
    }

    /// <summary>
    /// The page answers 200 even when its scripts are missing, and is then blank in a browser.
    /// </summary>
    [Theory]
    [InlineData("scalar.js")]
    [InlineData("scalar.aspnetcore.js")]
    [Trait("Mode", "Readonly")]
    public async Task ScalarResource_GetScript_IsReferencedAndServed(string script)
    {
        // Arrange
        var client = CreateClient();

        // Act
        var page = await client.GetStringAsync("/scalar", TestContext.Current.CancellationToken);
        var response = await client.GetAsync($"/scalar/{script}", TestContext.Current.CancellationToken);

        // Assert
        page.Should().Contain($"src=\"{script}\"");
        var content = await CheckResponseAndGetContentAsync(response, HttpStatusCode.OK, "text/javascript",
            cancellationToken: TestContext.Current.CancellationToken);
        content.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    [Trait("Mode", "Readonly")]
    public async Task ScalarResource_GetWithFeatureDisabled_ReturnsNotFound()
    {
        // Arrange
        var client = CreateClient(builderConfiguration: builder =>
            builder.UseSetting("Features:IsScalarEnabled", "false"));

        // Act
        var response = await client.GetAsync("/scalar", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
