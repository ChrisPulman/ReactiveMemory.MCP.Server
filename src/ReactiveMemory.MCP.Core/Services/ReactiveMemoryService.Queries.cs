// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Storage;

namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Implements memory queries operations.</summary>
public sealed partial class ReactiveMemoryService
{
    /// <summary>Checks for near-duplicate content already stored in the core.</summary>
    /// <param name="content">The content value.</param>
    /// <param name="threshold">The threshold value.</param>
    /// <returns>The operation result.</returns>
    public async Task<DuplicateCheckResult> CheckDuplicateAsync(string content, double threshold)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        var boundedThreshold = double.IsNaN(threshold) ? DefaultDuplicateThreshold : Math.Clamp(threshold, 0, 1);
        var normalizedContent = NormalizeForDuplicate(content);
        var exactMatches =
            (await _drawerStore.GetAllAsync())
            .Where(drawer => string.Equals(
                NormalizeForDuplicate(drawer.Text),
                normalizedContent,
                StringComparison.Ordinal))
            .Select(static drawer => new DuplicateMatch(
                drawer.Id,
                drawer.Sector,
                drawer.Vault,
                1.0,
                drawer.Text.Length <=
                    DuplicatePreviewLength ? drawer.Text : drawer.Text[..DuplicatePreviewLength]))
            .ToList();

        if (exactMatches.Count > 0)
        {
            return new(true, boundedThreshold, exactMatches);
        }

        var vectorResults = await _vectorStore.QueryAsync(content, DuplicateVectorQueryLimit);
        var matches = new List<DuplicateMatch>(vectorResults.Hits.Count);
        var requiredLexicalScore =
            Math.Min(
            MaximumDuplicateLexicalScore,
            Math.Max(
            MinimumDuplicateLexicalScore,
            boundedThreshold));
        for (var i = 0; i < vectorResults.Hits.Count; i++)
        {
            var hit = vectorResults.Hits[i];
            var lexicalScore = DuplicateLexicalScore(normalizedContent, NormalizeForDuplicate(hit.Content));
            var duplicateScore = Math.Max(hit.Similarity, lexicalScore);
            if (duplicateScore < boundedThreshold || lexicalScore < requiredLexicalScore)
            {
                continue;
            }

            matches.Add(new(
                hit.Id,
                GetMetadataValue(hit.Metadata, SectorKey),
                GetMetadataValue(hit.Metadata, VaultKey),
                duplicateScore,
                hit.Content.Length <=
                    DuplicatePreviewLength ? hit.Content : hit.Content[..DuplicatePreviewLength]));
        }

        return new(matches.Count > 0, boundedThreshold, matches);
    }

    /// <summary>Adds a verbatim drawer to the core.</summary>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="sourceFile">The sourceFile value.</param>
    /// <param name="addedBy">The addedBy value.</param>
    /// <returns>The operation result.</returns>
    public Task<AddDrawerResult> AddDrawerAsync(
        string sector,
        string vault,
        string content,
        string? sourceFile,
        string? addedBy)
        => WithDrawerMutationAsync(() => AddDrawerCoreAsync(sector, vault, content, sourceFile, addedBy, null));

    /// <summary>Deletes a drawer by identifier.</summary>
    /// <param name="drawerId">The drawerId value.</param>
    /// <returns>The operation result.</returns>
    public Task<DeleteDrawerResult> DeleteDrawerAsync(string drawerId)
        => WithDrawerMutationAsync(() => DeleteDrawerCoreAsync(drawerId));

    /// <summary>Fetches a single drawer with full metadata.</summary>
    /// <param name="drawerId">The drawerId value.</param>
    /// <returns>The operation result.</returns>
    public async Task<DrawerDetailsResult> GetDrawerAsync(string drawerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(drawerId);
        var drawer = await _drawerStore.GetByIdAsync(drawerId);
        return drawer is null
            ? new DrawerDetailsResult(null, false, "Drawer not found")
            : new DrawerDetailsResult(drawer, true);
    }

    /// <summary>Lists drawers with optional filters and paging.</summary>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="offset">The offset value.</param>
    /// <returns>The operation result.</returns>
    public Task<DrawerListResult> ListDrawersAsync(string? sector, string? vault, int limit, int offset)
        => ListDrawersCoreAsync(sector, vault, limit, offset);

    /// <summary>Runs migrate legacy storage with the default options.</summary>
    /// <returns>The operation result.</returns>
    public Task<StorageMigrationResult> MigrateLegacyStorageAsync() => MigrateLegacyStorageAsync(false);

    /// <summary>
    /// Inspects legacy vector indexes and optionally reconciles them with the drawer source of truth.
    /// </summary>
    /// <param name="apply">
    /// Whether detected vector upgrades should be persisted. The default is a non-destructive dry run.
    /// </param>
    /// <returns>A compatibility and migration summary.</returns>
    public Task<StorageMigrationResult> MigrateLegacyStorageAsync(bool apply)
        => WithDrawerMutationAsync(() => MigrateLegacyStorageCoreAsync(apply));

    /// <summary>Updates drawer content and/or filing location.</summary>
    /// <param name="drawerId">The drawerId value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public Task<UpdateDrawerResult> UpdateDrawerAsync(
        string drawerId,
        string? content,
        string? sector,
        string? vault)
        => WithDrawerMutationAsync(() => UpdateDrawerCoreAsync(drawerId, content, sector, vault));

    /// <summary>Adds a fact triple to the temporal knowledge graph.</summary>
    /// <param name="subject">The subject value.</param>
    /// <param name="predicate">The predicate value.</param>
    /// <param name="obj">The obj value.</param>
    /// <param name="validFrom">The validFrom value.</param>
    /// <param name="sourceVault">The sourceVault value.</param>
    /// <returns>The operation result.</returns>
    public async Task<KnowledgeGraphAddResult> KnowledgeGraphAddAsync(
        string subject,
        string predicate,
        string obj,
        string? validFrom,
        string? sourceVault)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(predicate);
        ArgumentException.ThrowIfNullOrWhiteSpace(obj);

        var normalizedPredicate = MemoryText.NormalizePredicate(predicate);
        var effectiveValidFrom = string.IsNullOrWhiteSpace(validFrom)
            ? DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd")
            : validFrom;
        var tripleId =
            await _knowledgeGraphStore.AddTripleAsync(
            subject,
            normalizedPredicate,
            obj,
            new TripleOptions
            {
                ValidFrom = effectiveValidFrom,
                SourceCloset = sourceVault
            });
        var result = new KnowledgeGraphAddResult(true, tripleId, subject, normalizedPredicate, obj);
        await _writeAheadLog.AppendAsync(
            "kg_add",
            LogPayload.Create(
            ("subject", subject),
            ("predicate", normalizedPredicate),
            ("obj", obj),
            ("validFrom", validFrom),
            ("sourceVault", sourceVault)),
            result);
        return result;
    }

    /// <summary>Invalidates an active fact triple.</summary>
    /// <param name="subject">The subject value.</param>
    /// <param name="predicate">The predicate value.</param>
    /// <param name="obj">The obj value.</param>
    /// <param name="ended">The ended value.</param>
    /// <returns>The operation result.</returns>
    public async Task<KnowledgeGraphInvalidateResult> KnowledgeGraphInvalidateAsync(
        string subject,
        string predicate,
        string obj,
        string? ended)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(predicate);
        ArgumentException.ThrowIfNullOrWhiteSpace(obj);

        var normalizedPredicate = MemoryText.NormalizePredicate(predicate);
        var value = string.IsNullOrWhiteSpace(ended)
            ? DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd")
            : ended;
        var invalidated = await _knowledgeGraphStore.InvalidateAsync(subject, normalizedPredicate, obj, value!);
        var result =
            invalidated
                ? new KnowledgeGraphInvalidateResult(true, subject, normalizedPredicate, obj, value!)
                : new KnowledgeGraphInvalidateResult(
                false,
                subject,
                normalizedPredicate,
                obj,
                value!,
                "No matching active fact was found.");
        await _writeAheadLog.AppendAsync(
            "kg_invalidate",
            LogPayload.Create(
            ("subject", subject),
            ("predicate", normalizedPredicate),
            ("obj", obj),
            ("ended", value)),
            result);
        return result;
    }

    /// <summary>Queries facts for an entity.</summary>
    /// <param name="entity">The entity value.</param>
    /// <param name="asOf">The asOf value.</param>
    /// <param name="direction">The direction value.</param>
    /// <returns>The operation result.</returns>
    public async Task<KnowledgeGraphQueryResult> KnowledgeGraphQueryAsync(
        string entity,
        string? asOf,
        string? direction)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entity);
        var actualDirection = string.IsNullOrWhiteSpace(direction) ? "both" : direction!.ToLowerInvariant();
        if (actualDirection is not ("outgoing" or "incoming" or "both"))
        {
            throw new ArgumentException("direction must be outgoing, incoming, or both.", nameof(direction));
        }

        var facts = await _knowledgeGraphStore.QueryEntityAsync(entity, asOf, actualDirection);
        return new(entity, actualDirection, asOf, facts);
    }

    /// <summary>Returns a timeline of fact changes.</summary>
    /// <param name="entity">The entity value.</param>
    /// <returns>The operation result.</returns>
    public async Task<KnowledgeGraphTimelineResult> KnowledgeGraphTimelineAsync(string? entity)
        => new(entity, await _knowledgeGraphStore.TimelineAsync(entity));

    /// <summary>Returns knowledge graph statistics.</summary>
    /// <returns>The operation result.</returns>
    public Task<KnowledgeGraphStatsResult> KnowledgeGraphStatsAsync() => _knowledgeGraphStore.StatsAsync();

    /// <summary>Traverses the derived vault graph.</summary>
    /// <param name="startVault">The startVault value.</param>
    /// <param name="maxHops">The maxHops value.</param>
    /// <returns>The operation result.</returns>
    public async Task<TraverseResult> TraverseAsync(string startVault, int maxHops)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(startVault);
        return CoreGraphService.Traverse(await _drawerStore.GetAllAsync(), startVault, maxHops);
    }

    /// <summary>Finds implicit tunnel vaults across sectors.</summary>
    /// <param name="sectorA">The sectorA value.</param>
    /// <param name="sectorB">The sectorB value.</param>
    /// <returns>The operation result.</returns>
    public async Task<TunnelsResult> FindTunnelsAsync(string? sectorA, string? sectorB)
        => CoreGraphService.FindTunnels(await _drawerStore.GetAllAsync(), sectorA, sectorB);

    /// <summary>Returns implicit graph statistics.</summary>
    /// <returns>The operation result.</returns>
    public async Task<GraphStatsResult> GraphStatsAsync()
        => CoreGraphService.Stats(await _drawerStore.GetAllAsync());
}
