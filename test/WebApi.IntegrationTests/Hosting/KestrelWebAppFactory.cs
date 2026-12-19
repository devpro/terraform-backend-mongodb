using System;
using System.Linq;
using System.Net;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Devpro.TerraformBackend.WebApi.IntegrationTests.Hosting;

public class KestrelWebAppFactory<TEntryPoint> : WebApplicationFactory<TEntryPoint>
    where TEntryPoint : class
{
    private int _serverPort;

    public KestrelWebAppFactory()
    {
        UseKestrel(options => options.Listen(IPAddress.Loopback, 0));
    }

    public string ServerAddress
    {
        get
        {
            EnsureServerStarted();
            return $"http://127.0.0.1:{_serverPort}";
        }
    }

    private void EnsureServerStarted()
    {
        if (_serverPort != 0) return;

        // starts Kestrel before reading the address feature, so the dynamic port is bound
        StartServer();

        var server = Services.GetRequiredService<IServer>();
        var addressesFeature = server.Features.Get<IServerAddressesFeature>();
        var address = addressesFeature?.Addresses.FirstOrDefault()
                      ?? throw new InvalidOperationException("No bound address found.");

        // parses with Uri, because an IPv6 address such as "http://[::]:51234" contains colons
        var uri = new Uri(address);
        _serverPort = uri.Port;
    }
}
