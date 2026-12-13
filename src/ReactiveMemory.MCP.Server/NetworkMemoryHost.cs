// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.AspNetCore;
using ReactiveMemory.MCP.Core.Configuration;
using ReactiveMemory.MCP.Core.Wiring;
using ReactiveMemory.MCP.Server.Tools;

namespace ReactiveMemory.MCP.Server;

/// <summary>Hosts one shared memory core for authenticated network clients.</summary>
public static class NetworkMemoryHost
{
    /// <summary>Authorization scheme prefix for the shared secret.</summary>
    private const string BearerPrefix = "Bearer ";

    /// <summary>Creates the authenticated Streamable HTTP host from application configuration.</summary>
    /// <param name="args">Application arguments.</param>
    /// <returns>The configured shared core host.</returns>
    public static IHost Create(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var apiKey = builder.Configuration["ReactiveMemoryServer:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length < 32)
        {
            throw new InvalidOperationException(
                "HTTP transport requires ReactiveMemoryServer:ApiKey with at least 32 characters.");
        }

        var allowedHosts = (builder.Configuration["AllowedHosts"] ?? "localhost;127.0.0.1;[::1]")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (allowedHosts.Length == 0 ||
            Array.Exists(allowedHosts, static host => host.Contains('*', StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("HTTP transport requires exact AllowedHosts entries.");
        }

        var allowedOrigins = builder.Configuration.GetSection("ReactiveMemoryServer:AllowedOrigins")
            .Get<string[]>() ?? [];
        var expectedKeyHash = SHA256.HashData(Encoding.UTF8.GetBytes(apiKey));
        _ = builder.Services.AddReactiveMemory(
            builder.Configuration.GetSection("ReactiveMemory").Get<ReactiveMemoryOptions>(),
            enableProjectCatalog: false);
        _ = builder.Services.AddMcpServer(static options => options.ServerInfo = Program.CreateServerInfo())
            .WithHttpTransport(static options => options.SessionMode = HttpServerSessionMode.Stateless);
        MemoryToolRegistration.Register(builder.Services, includeLocalTools: false);

        var app = builder.Build();
        _ = app.Use(async (context, next) =>
        {
            var rejection = GetRejectionStatus(context, allowedHosts, allowedOrigins, expectedKeyHash);
            if (rejection is null)
            {
                await next(context);
                return;
            }

            context.Response.StatusCode = rejection.Value;
            if (rejection != StatusCodes.Status401Unauthorized)
            {
                return;
            }

            context.Response.Headers.WWWAuthenticate = "Bearer";
        });
        _ = app.MapMcp("/mcp");
        return app;
    }

    /// <summary>Validates access to the shared memory endpoint.</summary>
    /// <param name="context">The incoming request and connection.</param>
    /// <param name="allowedHosts">The configured hostnames.</param>
    /// <param name="allowedOrigins">The configured browser origins.</param>
    /// <param name="expectedKeyHash">The digest of the shared credential.</param>
    /// <returns>The rejection status, if the request should be rejected.</returns>
    private static int? GetRejectionStatus(
        HttpContext context,
        string[] allowedHosts,
        string[] allowedOrigins,
        byte[] expectedKeyHash)
    {
        if (!allowedHosts.Contains(context.Request.Host.Host, StringComparer.OrdinalIgnoreCase))
        {
            return StatusCodes.Status400BadRequest;
        }

        if (!context.Request.IsHttps &&
            (context.Connection.RemoteIpAddress is not { } address || !IPAddress.IsLoopback(address)))
        {
            return StatusCodes.Status403Forbidden;
        }

        if (context.Request.Headers.TryGetValue("Origin", out var origin) &&
            (origin.Count != 1 || !allowedOrigins.Contains(origin[0], StringComparer.Ordinal)))
        {
            return StatusCodes.Status403Forbidden;
        }

        var authorization = context.Request.Headers.Authorization.ToString();
        return authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase) &&
            CryptographicOperations.FixedTimeEquals(
                expectedKeyHash,
                SHA256.HashData(Encoding.UTF8.GetBytes(authorization[BearerPrefix.Length..])))
            ? null
            : StatusCodes.Status401Unauthorized;
    }
}
