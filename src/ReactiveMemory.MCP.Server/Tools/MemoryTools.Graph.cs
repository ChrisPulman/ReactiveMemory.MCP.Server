// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using ReactiveMemory.MCP.Core.Services;
using ReactiveMemory.MCP.Core.Tools;
using ReactiveMemory.MCP.Server.Serialization;

namespace ReactiveMemory.MCP.Server.Tools;

/// <summary>MCP handlers for graph facts and tunnels.</summary>
internal sealed partial class MemoryTools
{
    /// <summary>Executes the KnowledgeGraphQueryAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="entity">The entity value.</param>
    /// <param name="asOf">The asOf value.</param>
    /// <param name="direction">The direction value.</param>
    [McpServerTool(Name = "reactivememory_facts_query")]
    [Description("Query the temporal knowledge graph")]
    internal static async Task<string> KnowledgeGraphQueryAsync(
        ReactiveMemoryService service,
        string entity,
        string? asOf = null,
        string? direction = "both")
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.KnowledgeGraphQueryAsync(
            service,
            entity,
            asOf,
            direction));
    }

    /// <summary>Executes the KnowledgeGraphAddAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="subject">The subject value.</param>
    /// <param name="predicate">The predicate value.</param>
    /// <param name="object">The object value.</param>
    /// <param name="validFrom">The validFrom value.</param>
    /// <param name="sourceVault">The sourceVault value.</param>
    [McpServerTool(Name = "reactivememory_facts_add")]
    [Description("Add a fact to the temporal knowledge graph")]
    internal static async Task<string> KnowledgeGraphAddAsync(
        ReactiveMemoryService service,
        string subject,
        string predicate,
        string @object,
        string? validFrom = null,
        string? sourceVault = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.KnowledgeGraphAddAsync(
            service,
            subject,
            predicate,
            @object,
            validFrom,
            sourceVault));
    }

    /// <summary>Executes the KnowledgeGraphInvalidateAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="subject">The subject value.</param>
    /// <param name="predicate">The predicate value.</param>
    /// <param name="object">The object value.</param>
    /// <param name="ended">The ended value.</param>
    [McpServerTool(Name = "reactivememory_facts_invalidate")]
    [Description("Mark a fact as no longer true")]
    internal static async Task<string> KnowledgeGraphInvalidateAsync(
        ReactiveMemoryService service,
        string subject,
        string predicate,
        string @object,
        string? ended = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.KnowledgeGraphInvalidateAsync(
            service,
            subject,
            predicate,
            @object,
            ended));
    }

    /// <summary>Executes the KnowledgeGraphTimelineAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="entity">The entity value.</param>
    [McpServerTool(Name = "reactivememory_facts_timeline")]
    [Description("Chronological timeline of facts")]
    internal static async Task<string> KnowledgeGraphTimelineAsync(ReactiveMemoryService service, string? entity = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.KnowledgeGraphTimelineAsync(service, entity));
    }

    /// <summary>Executes the KnowledgeGraphStatsAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_facts_stats")]
    [Description("Knowledge graph statistics")]
    internal static async Task<string> KnowledgeGraphStatsAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.KnowledgeGraphStatsAsync(service));
    }

    /// <summary>Executes the TraverseAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="startVault">The startVault value.</param>
    /// <param name="maxHops">The maxHops value.</param>
    [McpServerTool(Name = "reactivememory_traverse")]
    [Description("Walk the core graph from a vault")]
    internal static async Task<string> TraverseAsync(ReactiveMemoryService service, string startVault, int maxHops = 2)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.TraverseAsync(service, startVault, maxHops));
    }

    /// <summary>Executes the FindTunnelsAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="sectorA">The sectorA value.</param>
    /// <param name="sectorB">The sectorB value.</param>
    [McpServerTool(Name = "reactivememory_find_tunnels")]
    [Description("Find implicit vault tunnels that bridge sectors")]
    internal static async Task<string> FindTunnelsAsync(
        ReactiveMemoryService service,
        string? sectorA = null,
        string? sectorB = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.FindTunnelsAsync(service, sectorA, sectorB));
    }

    /// <summary>Executes the GraphStatsAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_graph_stats")]
    [Description("Core graph statistics")]
    internal static async Task<string> GraphStatsAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.GraphStatsAsync(service));
    }

    /// <summary>Executes the CreateTunnelAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="context">The request containing both locations and optional metadata.</param>
    [McpServerTool(Name = "reactivememory_create_tunnel")]
    [Description("Create or update an explicit tunnel between sectors/vaults")]
    internal static async Task<string> CreateTunnelAsync(
        ReactiveMemoryService service,
        RequestContext<CallToolRequestParams> context)
    {
        ArgumentNullException.ThrowIfNull(service);
        var arguments = context.Params?.Arguments ?? throw new ArgumentException("Tunnel arguments are required.");
        var request = JsonSerializer.SerializeToElement(arguments)
            .Deserialize<CreateTunnelRequest>(JsonSerializerOptions.Web)
            ?? throw new ArgumentException("Tunnel arguments are required.");
        return JsonOutput.Serialize(await service.CreateTunnelAsync(request));
    }

    /// <summary>Executes the ListTunnelsAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    [McpServerTool(Name = "reactivememory_list_tunnels")]
    [Description("List explicit tunnels, optionally filtered by sector")]
    internal static async Task<string> ListTunnelsAsync(ReactiveMemoryService service, string? sector = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.ListTunnelsAsync(service, sector));
    }

    /// <summary>Executes the DeleteTunnelAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="tunnelId">The tunnelId value.</param>
    [McpServerTool(Name = "reactivememory_delete_tunnel")]
    [Description("Delete an explicit tunnel by ID")]
    internal static async Task<string> DeleteTunnelAsync(ReactiveMemoryService service, string tunnelId)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.DeleteTunnelAsync(service, tunnelId));
    }

    /// <summary>Executes the FollowTunnelsAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    [McpServerTool(Name = "reactivememory_follow_tunnels")]
    [Description("Follow explicit tunnels from a sector/vault to connected drawers")]
    internal static async Task<string> FollowTunnelsAsync(ReactiveMemoryService service, string sector, string vault)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.FollowTunnelsAsync(service, sector, vault));
    }
}
