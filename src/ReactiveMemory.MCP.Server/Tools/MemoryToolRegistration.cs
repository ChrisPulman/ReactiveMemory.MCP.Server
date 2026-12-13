// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Schema;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using ReactiveMemory.MCP.Core.Services;

namespace ReactiveMemory.MCP.Server.Tools;

/// <summary>Registers the server's MCP handlers and their wire schemas.</summary>
internal static class MemoryToolRegistration
{
    /// <summary>Registers shared tools and optionally adds tools that manage the host.</summary>
    /// <param name="services">The server's service collection.</param>
    /// <param name="includeLocalTools">Whether to include host administration tools.</param>
    internal static void Register(IServiceCollection services, bool includeLocalTools)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        foreach (var method in typeof(MemoryTools).GetMethods(flags))
        {
            if (method.GetCustomAttribute<McpServerToolAttribute>() is { Name: { } name } &&
                (includeLocalTools || IsSharedTool(name)))
            {
                _ = services.AddSingleton(provider => CreateTool(method, provider));
            }
        }
    }

    /// <summary>Creates the SDK handler and publishes the flat tunnel schema for MCP clients.</summary>
    /// <param name="method">The annotated server handler.</param>
    /// <param name="provider">The services injected into tool calls.</param>
    /// <returns>The configured MCP tool.</returns>
    private static McpServerTool CreateTool(MethodInfo method, IServiceProvider provider)
    {
        var tool = McpServerTool.Create(
            method,
            method.IsStatic ? null : new MemoryTools(),
            new() { Services = provider });
        if (method.Name == nameof(MemoryTools.CreateTunnelAsync))
        {
            var schema = JsonSerializerOptions.Web.GetJsonSchemaAsNode(
                typeof(CreateTunnelRequest),
                new() { TreatNullObliviousAsNonNullable = true });
            tool.ProtocolTool.InputSchema = JsonSerializer.SerializeToElement(schema);
        }

        return tool;
    }

    /// <summary>Determines whether a tool can be exposed to network clients.</summary>
    /// <param name="name">The MCP tool name.</param>
    /// <returns>Whether the tool operates on shared memory.</returns>
    private static bool IsSharedTool(string name) => name is not (
        "reactivememory_catalog_project" or "reactivememory_catalog_status" or "reactivememory_catalog_cancel"
        or "reactivememory_reconnect" or "reactivememory_hook_settings" or "reactivememory_memories_filed_away"
        or "reactivememory_migrate_legacy_storage" or "reactivememory_local_model_status");
}
