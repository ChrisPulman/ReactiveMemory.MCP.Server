// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ReactiveMemory.MCP.Server;

namespace ReactiveMemory.MCP.Tests;

/// <summary>Verifies authenticated network transport isolation and shared memory access.</summary>
public class NetworkMemoryHostTests
{
    /// <summary>Key size for the temporary TLS certificate.</summary>
    private const int CertificateKeySize = 2048;

    /// <summary>Request deadline used by network test clients.</summary>
    private const int RequestTimeoutSeconds = 15;

    /// <summary>Shared fixture value for --transport.</summary>
    private const string Transport = "--transport";

    /// <summary>Shared fixture value for --ReactiveMemoryServer:ApiKey.</summary>
    private const string ReactiveMemoryServerApiKey = "--ReactiveMemoryServer:ApiKey";

    /// <summary>Shared credential used by the test clients and host.</summary>
    private const string ApiKey = "reactive-memory-network-test-key-123456789";

    /// <summary>Rejects HTTP mode before startup when its credential is missing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Http_Requires_A_Strong_Configured_Credential()
    {
        await Assert.That(static () => Program.CreateHost([Transport, "http", ReactiveMemoryServerApiKey, "short"]))
            .Throws<InvalidOperationException>();
    }

    /// <summary>Rejects wildcard allowed hosts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Http_Requires_Exact_Allowed_Hosts()
    {
        await Assert.That(static () => Program.CreateHost([
            Transport, "http",
            ReactiveMemoryServerApiKey, ApiKey,
            "--AllowedHosts", "*",
        ])).Throws<InvalidOperationException>();
    }

    /// <summary>Rejects missing credentials and untrusted browser origins before MCP dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Http_Rejects_Unauthenticated_And_Untrusted_Origin_Requests()
    {
        using var host = CreateHost();
        await host.StartAsync();
        try
        {
            using var client = CreateClient(host);
            var endpoint = new Uri(client.BaseAddress!, "/mcp");
            using var anonymous = await client.GetAsync(endpoint);
            await Assert.That(anonymous.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);

            client.DefaultRequestHeaders.Authorization = new("Bearer", ApiKey);
            client.DefaultRequestHeaders.Add("Origin", "https://untrusted.invalid");
            using var untrustedOrigin = await client.GetAsync(endpoint);
            await Assert.That(untrustedOrigin.StatusCode).IsEqualTo(HttpStatusCode.Forbidden);

            _ = client.DefaultRequestHeaders.Remove("Origin");
            client.DefaultRequestHeaders.Host = "untrusted.invalid";
            using var untrustedHost = await client.GetAsync(endpoint);
            await Assert.That(untrustedHost.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        }
        finally
        {
            await host.StopAsync();
        }
    }

    /// <summary>Lists shared tools over the wire and excludes host filesystem administration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Http_Exposes_Shared_Tools_And_Rejects_Local_Tool_Calls()
    {
        using var host = CreateHost();
        await host.StartAsync();
        try
        {
            using var http = CreateClient(host);
            await using var client = await CreateMcpClientAsync(http.BaseAddress!);
            var tools = await client.ListToolsAsync();
            await Assert.That(tools.Any(static tool => tool.Name == "reactivememory_memory_add")).IsTrue();
            await Assert.That(tools.Any(static tool => tool.Name == "reactivememory_context_pack")).IsTrue();
            await Assert.That(tools.Any(static tool => tool.Name == "reactivememory_catalog_project")).IsFalse();
            await Assert.That(tools.Any(static tool => tool.Name == "reactivememory_reconnect")).IsFalse();

            var content = $"Shared network memory {Guid.NewGuid():N}";
            var add = await client.CallToolAsync("reactivememory_add_drawer", new Dictionary<string, object?>
            {
                ["sector"] = "network",
                ["vault"] = "tests",
                ["content"] = content,
            });
            await Assert.That(add.IsError == true).IsFalse();

            await using var secondClient = await CreateMcpClientAsync(http.BaseAddress!);
            var list = await secondClient.CallToolAsync(
                "reactivememory_list_drawers",
                new Dictionary<string, object?>
            {
                ["sector"] = "network",
                ["vault"] = "tests",
            });
            await Assert.That(list.IsError == true).IsFalse();
            await Assert.That(list.Content.OfType<TextContentBlock>().Any(block => block.Text.Contains(
                content,
                StringComparison.Ordinal))).IsTrue();

            await Assert.That(async () => await client.CallToolAsync("reactivememory_catalog_project"))
                .Throws<McpException>();

            http.DefaultRequestHeaders.Authorization = new("Bearer", ApiKey);
            using var legacySse = await http.GetAsync(new Uri(http.BaseAddress!, "/mcp/sse"));
            await Assert.That(legacySse.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        }
        finally
        {
            await host.StopAsync();
        }
    }

    /// <summary>Checks that tunnel tools keep their flat arguments and defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Http_CreateTunnel_Uses_Existing_Protocol_Arguments()
    {
        const string toolName = "reactivememory_create_tunnel";
        using var host = CreateHost();
        await host.StartAsync();
        try
        {
            using var http = CreateClient(host);
            await using var client = await CreateMcpClientAsync(http.BaseAddress!);
            var tools = await client.ListToolsAsync();
            var schema = tools.Single(static tool => tool.Name == toolName).JsonSchema;
            var required = schema.GetProperty("required").EnumerateArray()
                .Select(static field => field.GetString() ?? string.Empty);
            await Assert.That(required).IsEquivalentTo(["sourceSector", "sourceVault", "targetSector", "targetVault"]);

            var result = await client.CallToolAsync(toolName, new Dictionary<string, object?>
            {
                ["sourceSector"] = "project-one",
                ["sourceVault"] = "decisions",
                ["targetSector"] = "project-two",
                ["targetVault"] = "decisions",
            });
            await Assert.That(result.IsError == true).IsFalse();
            using var content = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
            var tunnelType = content.RootElement.GetProperty("tunnel").GetProperty("tunnelType").GetString();
            await Assert.That(tunnelType).IsEqualTo("reference");
        }
        finally
        {
            await host.StopAsync();
        }
    }

    /// <summary>Negotiates MCP through a real Kestrel TLS connection using a pinned test certificate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Https_Accepts_Authenticated_Client_With_Pinned_Server_Certificate()
    {
        using var key = RSA.Create(CertificateKeySize);
        var request = new CertificateRequest(
            "CN=127.0.0.1",
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());
        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow.AddHours(1));
        var certificatePath = Path.Combine(Path.GetTempPath(), $"reactive-memory-{Guid.NewGuid():N}.pfx");
        await File.WriteAllBytesAsync(certificatePath, certificate.Export(X509ContentType.Pfx));
        try
        {
            using var host = CreateHost(
                "--urls",
                "https://127.0.0.1:0",
                "--Kestrel:Certificates:Default:Path",
                certificatePath);
            await host.StartAsync();
            try
            {
                using var addressClient = CreateClient(host);
                var expectedCertificate = certificate.GetCertHash(HashAlgorithmName.SHA256);
                using var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (_, received, _, _) =>
                        received is not null && CryptographicOperations.FixedTimeEquals(
                            expectedCertificate,
                            received.GetCertHash(HashAlgorithmName.SHA256)),
                };
                using var http = CreateTlsClient(handler);
                await using var client = await McpClient.CreateAsync(new HttpClientTransport(
                    CreateTransportOptions(addressClient.BaseAddress!),
                    http));
                var tools = await client.ListToolsAsync();
                await Assert.That(tools.Any(static tool => tool.Name == "reactivememory_context_pack")).IsTrue();
            }
            finally
            {
                await host.StopAsync();
            }
        }
        finally
        {
            File.Delete(certificatePath);
        }
    }

    /// <summary>Connects an authenticated MCP client to the test host.</summary>
    /// <param name="address">The test host base address.</param>
    /// <returns>The connected client.</returns>
    private static Task<McpClient> CreateMcpClientAsync(Uri address) =>
        McpClient.CreateAsync(new HttpClientTransport(CreateTransportOptions(address)));

    /// <summary>Configures an authenticated Streamable HTTP transport.</summary>
    /// <param name="address">The base address for the MCP endpoint.</param>
    /// <returns>Client transport options.</returns>
    private static HttpClientTransportOptions CreateTransportOptions(Uri address) => new()
    {
        Endpoint = new(address, "/mcp"),
        TransportMode = HttpTransportMode.StreamableHttp,
        AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {ApiKey}" },
    };

    /// <summary>Creates a test host with isolated data paths and a dynamic local port.</summary>
    /// <param name="additionalArgs">The configuration overrides for this test.</param>
    /// <returns>The configured host.</returns>
    private static IHost CreateHost(params string[] additionalArgs)
    {
        var root = Path.Combine(Path.GetTempPath(), "reactive-memory-network", Guid.NewGuid().ToString("N"));
        return Program.CreateHost([
            Transport, "http",
            "--urls", "http://127.0.0.1:0",
            "--AllowedHosts", "127.0.0.1",
            ReactiveMemoryServerApiKey, ApiKey,
            "--ReactiveMemory:CorePath", Path.Combine(root, "core"),
            "--ReactiveMemory:WalRootPath", Path.Combine(root, "wal"),
            "--ReactiveMemory:HookStatePath", Path.Combine(root, "hooks"),
            .. additionalArgs,
        ]);
    }

    /// <summary>Finds the bound address and creates a client for the test host.</summary>
    /// <param name="host">The started host.</param>
    /// <returns>A client using the test host address.</returns>
    private static HttpClient CreateClient(IHost host)
    {
        var addresses = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        return new()
        {
            BaseAddress = new(addresses.Addresses.Single()),
            Timeout = TimeSpan.FromSeconds(RequestTimeoutSeconds),
        };
    }

    /// <summary>Creates a client whose handler validates the test server certificate.</summary>
    /// <param name="handler">The handler configured with the expected certificate.</param>
    /// <returns>The TLS test client.</returns>
    private static HttpClient CreateTlsClient(HttpClientHandler handler) => new(handler);
}
