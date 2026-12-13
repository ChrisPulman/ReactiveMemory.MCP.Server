// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Services;

namespace ReactiveMemory.MCP.Core.Tools;

/// <summary>Tool-shaped façade used by tests and the MCP server layer.</summary>
public static partial class ReactiveMemoryTools
{
    /// <summary>Runs knowledge graph query with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="entity">The entity value.</param>
    /// <returns>The operation result.</returns>
    public static Task<KnowledgeGraphQueryResult> KnowledgeGraphQueryAsync(
            ReactiveMemoryService service,
            string entity) =>
            KnowledgeGraphQueryAsync(
            service,
            entity,
            null,
            "both");

    /// <summary>Runs knowledge graph query with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="entity">The entity value.</param>
    /// <param name="asOf">The as of value.</param>
    /// <returns>The operation result.</returns>
    public static Task<KnowledgeGraphQueryResult> KnowledgeGraphQueryAsync(
            ReactiveMemoryService service,
            string entity,
            string? asOf) =>
            KnowledgeGraphQueryAsync(
            service,
            entity,
            asOf,
            "both");

    /// <summary>Documents the KnowledgeGraphQueryAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "entity">The entity value.</param>
    /// <param name = "asOf">The asOf value.</param>
    /// <param name = "direction">The direction value.</param>
    public static Task<KnowledgeGraphQueryResult> KnowledgeGraphQueryAsync(
        ReactiveMemoryService service,
        string entity,
        string? asOf,
        string? direction)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.KnowledgeGraphQueryAsync(entity, asOf, direction);
    }

    /// <summary>Runs knowledge graph add with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="subject">The subject value.</param>
    /// <param name="predicate">The predicate value.</param>
    /// <param name="obj">The obj value.</param>
    /// <returns>The operation result.</returns>
    public static Task<KnowledgeGraphAddResult> KnowledgeGraphAddAsync(
            ReactiveMemoryService service,
            string subject,
            string predicate,
            string obj) =>
            KnowledgeGraphAddAsync(
            service,
            subject,
            predicate,
            obj,
            null,
            null);

    /// <summary>Runs knowledge graph add with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="subject">The subject value.</param>
    /// <param name="predicate">The predicate value.</param>
    /// <param name="obj">The obj value.</param>
    /// <param name="validFrom">The valid from value.</param>
    /// <returns>The operation result.</returns>
    public static Task<KnowledgeGraphAddResult> KnowledgeGraphAddAsync(
            ReactiveMemoryService service,
            string subject,
            string predicate,
            string obj,
            string? validFrom) =>
            KnowledgeGraphAddAsync(
            service,
            subject,
            predicate,
            obj,
            validFrom,
            null);

    /// <summary>Documents the KnowledgeGraphAddAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "subject">The subject value.</param>
    /// <param name = "predicate">The predicate value.</param>
    /// <param name = "obj">The obj value.</param>
    /// <param name = "validFrom">The validFrom value.</param>
    /// <param name = "sourceVault">The sourceVault value.</param>
    public static Task<KnowledgeGraphAddResult> KnowledgeGraphAddAsync(
        ReactiveMemoryService service,
        string subject,
        string predicate,
        string obj,
        string? validFrom,
        string? sourceVault)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.KnowledgeGraphAddAsync(subject, predicate, obj, validFrom, sourceVault);
    }

    /// <summary>Runs knowledge graph invalidate with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="subject">The subject value.</param>
    /// <param name="predicate">The predicate value.</param>
    /// <param name="obj">The obj value.</param>
    /// <returns>The operation result.</returns>
    public static Task<KnowledgeGraphInvalidateResult> KnowledgeGraphInvalidateAsync(
            ReactiveMemoryService service,
            string subject,
            string predicate,
            string obj) =>
            KnowledgeGraphInvalidateAsync(
            service,
            subject,
            predicate,
            obj,
            null);

    /// <summary>Documents the KnowledgeGraphInvalidateAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "subject">The subject value.</param>
    /// <param name = "predicate">The predicate value.</param>
    /// <param name = "obj">The obj value.</param>
    /// <param name = "ended">The ended value.</param>
    public static Task<KnowledgeGraphInvalidateResult> KnowledgeGraphInvalidateAsync(
        ReactiveMemoryService service,
        string subject,
        string predicate,
        string obj,
        string? ended)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.KnowledgeGraphInvalidateAsync(subject, predicate, obj, ended);
    }

    /// <summary>Runs knowledge graph timeline with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <returns>The operation result.</returns>
    public static Task<KnowledgeGraphTimelineResult> KnowledgeGraphTimelineAsync(ReactiveMemoryService service) =>
            KnowledgeGraphTimelineAsync(
            service,
            null);

    /// <summary>Documents the KnowledgeGraphTimelineAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "entity">The entity value.</param>
    public static Task<KnowledgeGraphTimelineResult> KnowledgeGraphTimelineAsync(
        ReactiveMemoryService service,
        string? entity)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.KnowledgeGraphTimelineAsync(entity);
    }

    /// <summary>Documents the KnowledgeGraphStatsAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static Task<KnowledgeGraphStatsResult> KnowledgeGraphStatsAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.KnowledgeGraphStatsAsync();
    }

    /// <summary>Runs traverse with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="startVault">The start vault value.</param>
    /// <returns>The operation result.</returns>
    public static Task<TraverseResult> TraverseAsync(
            ReactiveMemoryService service,
            string startVault) =>
            TraverseAsync(
            service,
            startVault,
            DefaultTraversalHops);

    /// <summary>Documents the TraverseAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "startVault">The startVault value.</param>
    /// <param name = "maxHops">The maxHops value.</param>
    public static Task<TraverseResult> TraverseAsync(ReactiveMemoryService service, string startVault, int maxHops)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.TraverseAsync(startVault, maxHops);
    }

    /// <summary>Runs find tunnels with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <returns>The operation result.</returns>
    public static Task<TunnelsResult> FindTunnelsAsync(ReactiveMemoryService service) =>
            FindTunnelsAsync(
            service,
            null,
            null);

    /// <summary>Runs find tunnels with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="sectorA">The sector a value.</param>
    /// <returns>The operation result.</returns>
    public static Task<TunnelsResult> FindTunnelsAsync(
            ReactiveMemoryService service,
            string? sectorA) =>
            FindTunnelsAsync(
            service,
            sectorA,
            null);

    /// <summary>Documents the FindTunnelsAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "sectorA">The sectorA value.</param>
    /// <param name = "sectorB">The sectorB value.</param>
    public static Task<TunnelsResult> FindTunnelsAsync(
        ReactiveMemoryService service,
        string? sectorA,
        string? sectorB)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.FindTunnelsAsync(sectorA, sectorB);
    }

    /// <summary>Documents the GraphStatsAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static Task<GraphStatsResult> GraphStatsAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.GraphStatsAsync();
    }

    /// <summary>Creates a connection between memory locations.</summary>
    /// <param name = "service">The memory service.</param>
    /// <param name = "request">The connection details.</param>
    /// <returns>The created tunnel.</returns>
    public static Task<CreateTunnelResult> CreateTunnelAsync(
        ReactiveMemoryService service,
        CreateTunnelRequest request)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.CreateTunnelAsync(request);
    }

    /// <summary>Runs list tunnels with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <returns>The operation result.</returns>
    public static Task<ExplicitTunnelsResult> ListTunnelsAsync(ReactiveMemoryService service) =>
            ListTunnelsAsync(
            service,
            null);

    /// <summary>Documents the ListTunnelsAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "sector">The sector value.</param>
    public static Task<ExplicitTunnelsResult> ListTunnelsAsync(ReactiveMemoryService service, string? sector)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ListTunnelsAsync(sector);
    }

    /// <summary>Documents the DeleteTunnelAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "tunnelId">The tunnelId value.</param>
    public static Task<DeleteTunnelResult> DeleteTunnelAsync(ReactiveMemoryService service, string tunnelId)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.DeleteTunnelAsync(tunnelId);
    }

    /// <summary>Documents the FollowTunnelsAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    public static Task<FollowTunnelsResult> FollowTunnelsAsync(
        ReactiveMemoryService service,
        string sector,
        string vault)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.FollowTunnelsAsync(sector, vault);
    }

    /// <summary>Runs diary write with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="entry">The entry value.</param>
    /// <returns>The operation result.</returns>
    public static Task<DiaryWriteResult> DiaryWriteAsync(
            ReactiveMemoryService service,
            string agentName,
            string entry) =>
            DiaryWriteAsync(
            service,
            agentName,
            entry,
            null);

    /// <summary>Documents the DiaryWriteAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "agentName">The agentName value.</param>
    /// <param name = "entry">The entry value.</param>
    /// <param name = "topic">The topic value.</param>
    public static Task<DiaryWriteResult> DiaryWriteAsync(
        ReactiveMemoryService service,
        string agentName,
        string entry,
        string? topic)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.DiaryWriteAsync(agentName, entry, topic);
    }

    /// <summary>Runs diary read with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <returns>The operation result.</returns>
    public static Task<DiaryReadResult> DiaryReadAsync(
            ReactiveMemoryService service,
            string agentName) =>
            DiaryReadAsync(
            service,
            agentName,
            DefaultDiaryLimit);

    /// <summary>Documents the DiaryReadAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "agentName">The agentName value.</param>
    /// <param name = "lastN">The lastN value.</param>
    public static Task<DiaryReadResult> DiaryReadAsync(ReactiveMemoryService service, string agentName, int lastN)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.DiaryReadAsync(agentName, lastN);
    }

    /// <summary>Documents the EntityLookupAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "name">The name value.</param>
    public static Task<EntityLookupResult> EntityLookupAsync(ReactiveMemoryService service, string name)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.EntityLookupAsync(name);
    }

    /// <summary>Documents the EntityListAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static Task<EntityListResult> EntityListAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.EntityListAsync();
    }
}
