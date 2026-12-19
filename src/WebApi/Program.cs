var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddControllers();
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>(BasicAuthenticationClient.AuthenticationScheme, null);
builder.Services.AddHealthChecks()
    .AddCheck<MongoDbHealthCheck>("mongodb", timeout: ApplicationConfiguration.HealthCheckTimeout);
builder.Services.AddInvalidModelStateLog();

var configuration = new ApplicationConfiguration(builder.Configuration);
builder.Services.AddSingleton(configuration);
builder.Services.AddMongoDbInfrastructure(configuration);
builder.Services.AddOpenApiWithBasicAuth(configuration);
builder.Services.AddCredentialAuthentication(configuration);
builder.Services.AddTrustedProxies(configuration);

var app = builder.Build();

// runs first, so the lockout and the failure log see the client rather than the reverse proxy
app.UseForwardedHeaders();

// disables response caching, because a state holds every workspace secret in the clear
app.Use((context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    return next(context);
});

// registers both explicitly after forwarded headers, because the framework otherwise inserts them first
// and checks credentials before applying the client address
app.UseAuthentication();
app.UseAuthorization();

if (configuration.IsScalarEnabled)
{
    app.MapOpenApi()
        .AllowAnonymous();
    app.MapScalarApiReference(options =>
        {
            options
                .WithTitle(configuration.OpenApiInfo.Title ?? "Terraform MongoDB Backend API")
                .WithTheme(ScalarTheme.Kepler)
                .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
            options.AddPreferredSecuritySchemes("basic");
        })
        .AllowAnonymous();
}

if (configuration.IsHttpsRedirectionEnabled)
{
    app.UseHttpsRedirection();
}

app.MapControllers();
app.MapHealthChecks(ApplicationConfiguration.HealthCheckEndpoint)
    .AllowAnonymous();

await app.RunAsync();
