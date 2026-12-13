// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ReactiveMemory.MCP.Core.Configuration;
using ReactiveMemory.MCP.Core.Wiring;
using ReactiveMemory.MCP.Server.Tools;

namespace ReactiveMemory.MCP.Server;

/// <summary>Entry point for the ReactiveMemory MCP server.</summary>
public static class Program
{
    /// <summary>Create the host instance.</summary>
    /// <param name="args">Command line arguments.</param>
    /// <returns>The configured host.</returns>
    public static IHost CreateHost(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        var transport = builder.Configuration["transport"]
            ?? builder.Configuration["ReactiveMemoryServer:Transport"] ?? "stdio";
        if (string.Equals(transport, "http", StringComparison.OrdinalIgnoreCase))
        {
            return NetworkMemoryHost.Create(args);
        }

        if (!string.Equals(transport, "stdio", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Transport must be 'stdio' or 'http'.");
        }

        _ = builder.Logging.AddConsole(static options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        _ = builder.Services.AddReactiveMemory(
            builder.Configuration.GetSection("ReactiveMemory").Get<ReactiveMemoryOptions>());
        _ = builder.Services.AddMcpServer(static options => options.ServerInfo = CreateServerInfo())
            .WithStdioServerTransport();
        MemoryToolRegistration.Register(builder.Services, includeLocalTools: true);
        return builder.Build();
    }

    /// <summary>Main process entry point.</summary>
    /// <param name="args">Command line arguments.</param>
    /// <returns>An async completion task.</returns>
    public static Task Main(string[] args) => CreateHost(args).RunAsync();

    /// <summary>Creates consistent release metadata for every transport.</summary>
    /// <returns>The MCP server identity including its MinVer release version.</returns>
    internal static Implementation CreateServerInfo()
    {
        var version = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
        return new Implementation
        {
            Name = "reactivememory-mcp-server",
            Version = version?.Split('+')[0] ?? "1.2.0",
            Title = "ReactiveMemory MCP Server",
            Description = "Cross-agent and cross-project memory with prompt reaction, relays, diaries, "
                + "tunnels, and a temporal knowledge graph.",
        };
    }
}
