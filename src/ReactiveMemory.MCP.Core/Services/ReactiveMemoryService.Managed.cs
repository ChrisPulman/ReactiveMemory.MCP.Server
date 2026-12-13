// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Storage;

namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Implements memory managed operations.</summary>
public sealed partial class ReactiveMemoryService
{
    /// <summary>Classifies a memory/message before storage.</summary>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public Task<MemoryClassificationResult> ClassifyMemoryAsync(string content)
    {
        var normalizedContent = SanitizeContent(content);
        var category = ClassifyCategory(normalizedContent);
        var shouldStore =
            category is not MemoryClassificationCategory.Irrelevant
                and not MemoryClassificationCategory.SensitiveDoNotStore;
        var categoryKey = ToCategoryKey(category);
        var (sector, vault) = category == MemoryClassificationCategory.ShortTermContext
            ? (Options.PromptSector, Options.PromptVault)
            : GetStorageLocation(category);
        var confidence = category switch
        {
            MemoryClassificationCategory.SensitiveDoNotStore => SensitiveClassificationConfidence,
            MemoryClassificationCategory.PersonalPreference => PersonalPreferenceClassificationConfidence,
            MemoryClassificationCategory.ShortTermContext => ShortTermClassificationConfidence,
            MemoryClassificationCategory.Irrelevant => IrrelevantClassificationConfidence,
            _ => DurableClassificationConfidence,
        };
        var reason = category switch
        {
            _ when shouldStore => $"classified_as:{categoryKey}",
            MemoryClassificationCategory.SensitiveDoNotStore => "classification_rejected:sensitive_do_not_store",
            _ => "classification_rejected:irrelevant",
        };
        return Task.FromResult(new MemoryClassificationResult(
            category,
            shouldStore,
            confidence,
            reason,
            categoryKey,
            sector,
            vault));
    }

    /// <summary>Returns a should-store decision without writing memory.</summary>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public async Task<ShouldStoreMemoryResult> ShouldStoreMemoryAsync(string content)
    {
        var classification = await ClassifyMemoryAsync(content);
        return new(classification.ShouldStore, classification, classification.Reason);
    }

    /// <summary>Runs add memory with the default options.</summary>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AddMemoryAsync(string content) =>
        AddMemoryAsync(
        content,
        null,
        null,
        null);

    /// <summary>Runs add memory with the default options.</summary>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AddMemoryAsync(
        string content,
        string? agentName) =>
        AddMemoryAsync(
        content,
        agentName,
        null,
        null);

    /// <summary>Runs add memory with the default options.</summary>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AddMemoryAsync(
        string content,
        string? agentName,
        string? sector) =>
        AddMemoryAsync(
        content,
        agentName,
        sector,
        null);

    /// <summary>
    /// MCP-facing memory.add equivalent. Classifies before storing and never stores sensitive/do-not-store content.
    /// </summary>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AddMemoryAsync(
        string content,
        string? agentName,
        string? sector,
        string? vault)
        => AutoManageMemoryAsync(content, agentName, sector, vault, summariseIfLarge: false, prune: false);

    /// <summary>Runs get relevant memory with the default options.</summary>
    /// <param name="query">The query value.</param>
    /// <returns>The operation result.</returns>
    public Task<SearchResult> GetRelevantMemoryAsync(string query)
        => GetRelevantMemoryAsync(query, DefaultRelevantMemoryLimit, null);

    /// <summary>Runs get relevant memory with the default options.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <returns>The operation result.</returns>
    public Task<SearchResult> GetRelevantMemoryAsync(
        string query,
        int limit) =>
        GetRelevantMemoryAsync(
        query,
        limit,
        null);

    /// <summary>MCP-facing memory.getRelevant equivalent.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="category">The category value.</param>
    /// <returns>The operation result.</returns>
    public async Task<SearchResult> GetRelevantMemoryAsync(
        string query,
        int limit,
        MemoryClassificationCategory? category)
    {
        var filters = category is null
            ? null
            : new Dictionary<string, string?> { ["classification_category"] = ToCategoryKey(category.Value) };
        var vectorResults = await _vectorStore.QueryAsync(query, limit, filters);
        var hits = vectorResults.Hits
            .Select(static hit => new SearchHit(
                hit.Id,
                hit.Content,
                GetMetadataValue(hit.Metadata, SectorKey),
                GetMetadataValue(hit.Metadata, VaultKey),
                Path.GetFileName(GetMetadataValue(hit.Metadata, "source_file", "?")),
                hit.Similarity,
                TryParseCategory(GetMetadataValue(hit.Metadata, "classification_category", string.Empty))))
            .ToList();
        return new(query, filters ?? new Dictionary<string, string?>(), hits);
    }

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AutoManageMemoryAsync(string content) =>
        AutoManageMemoryAsync(
        content,
        null,
        null,
        null,
        true,
        true);

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AutoManageMemoryAsync(
        string content,
        string? agentName) =>
        AutoManageMemoryAsync(
        content,
        agentName,
        null,
        null,
        true,
        true);

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AutoManageMemoryAsync(
        string content,
        string? agentName,
        string? sector) =>
        AutoManageMemoryAsync(
        content,
        agentName,
        sector,
        null,
        true,
        true);

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AutoManageMemoryAsync(
        string content,
        string? agentName,
        string? sector,
        string? vault) =>
        AutoManageMemoryAsync(
        content,
        agentName,
        sector,
        vault,
        true,
        true);

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="summariseIfLarge">The summarise if large value.</param>
    /// <returns>The operation result.</returns>
    public Task<AutoManageMemoryResult> AutoManageMemoryAsync(
        string content,
        string? agentName,
        string? sector,
        string? vault,
        bool summariseIfLarge) =>
        AutoManageMemoryAsync(
        content,
        agentName,
        sector,
        vault,
        summariseIfLarge,
        true);

    /// <summary>
    /// MCP-facing memory.automanage equivalent. Performs classify -&gt; embed/store -&gt; optional summarise/prune.
    /// </summary>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="summariseIfLarge">The summariseIfLarge value.</param>
    /// <param name="prune">The prune value.</param>
    /// <returns>The operation result.</returns>
    public async Task<AutoManageMemoryResult> AutoManageMemoryAsync(
        string content,
        string? agentName,
        string? sector,
        string? vault,
        bool summariseIfLarge,
        bool prune)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        var classification = await ClassifyMemoryAsync(content);
        var auditEvents = new List<string> { $"classified:{classification.CategoryKey}" };
        if (!classification.ShouldStore)
        {
            return await RejectMemoryAsync(content, classification, auditEvents);
        }

        var resolvedSector = string.IsNullOrWhiteSpace(sector) ? classification.SuggestedSector : sector!;
        var resolvedVault = string.IsNullOrWhiteSpace(vault) ? classification.SuggestedVault : vault!;
        var add =
            await WithDrawerMutationAsync(() => AddDrawerCoreAsync(
            resolvedSector,
            resolvedVault,
            content,
            "memory.add",
            agentName,
            classification.Category));
        auditEvents.Add(add.Reason ==
            "already_exists" ? "store_skipped:already_exists" : "stored:drawer_vector_upserted");

        MemorySummaryResult? summary = null;
        if (summariseIfLarge)
        {
            var similarCategory = await ListDrawersAsync(null, resolvedVault, limit: 200, offset: 0);
            if (similarCategory.Total >= Math.Max(1, Options.AutoManageSummaryThreshold))
            {
                summary = await SummariseMemoriesAsync(
                    similarCategory.Drawers.Select(static item => item.Text),
                    classification.Category);
                auditEvents.Add("summary_completed:threshold_reached");
            }
        }

        MemoryPruneResult? pruning = null;
        if (prune)
        {
            var automaticPrune = await TryRunAutomaticPruneAsync();
            pruning = automaticPrune.Result;
            auditEvents.Add(automaticPrune.AuditEvent);
        }

        await _writeAheadLog.AppendAsync(
            "memory_automanage",
            LogPayload.Create(
                ("CategoryKey", classification.CategoryKey),
                ("content", content),
                ("agentName", agentName)),
            LogPayload.Create(
                (DrawerIdKey, add.DrawerId),
                (ReasonKey, add.Reason)));
        return new(add.Reason is null, add.DrawerId, classification, auditEvents, add.Reason, summary, pruning);
    }

    /// <summary>Runs summarise memories with the default options.</summary>
    /// <param name="memories">The memories value.</param>
    /// <returns>The operation result.</returns>
    public Task<MemorySummaryResult> SummariseMemoriesAsync(IEnumerable<string> memories) =>
        SummariseMemoriesAsync(
        memories,
        null);

    /// <summary>
    /// Summarises memories using a linked local model when available, otherwise deterministic local compression.
    /// </summary>
    /// <param name="memories">The memories value.</param>
    /// <param name="category">The category value.</param>
    /// <returns>The operation result.</returns>
    public async Task<MemorySummaryResult> SummariseMemoriesAsync(
        IEnumerable<string> memories,
        MemoryClassificationCategory? category)
    {
        ArgumentNullException.ThrowIfNull(memories);
        var items =
            memories.Select(static item => item?.Trim())
                .Where(static item => !string.IsNullOrWhiteSpace(item)).Cast<string>().ToList();
        var auditEvents = new List<string>();
        if (items.Count == 0)
        {
            return new(string.Empty, 0, category, false, "deterministic-fallback", ["summary_empty_input"]);
        }

        var prompt = BuildSummaryPrompt(items, category);
        var generation = await _localModelRuntime.TryGenerateTextAsync(prompt);
        if (generation.Success && !string.IsNullOrWhiteSpace(generation.Text))
        {
            auditEvents.Add($"summary_local_model:{generation.Provider}");
            return new(generation.Text!.Trim(), items.Count, category, true, generation.Provider, auditEvents);
        }

        if (!string.IsNullOrWhiteSpace(generation.Error))
        {
            auditEvents.Add($"summary_local_model_unavailable:{generation.Error}");
        }

        auditEvents.Add("summary_deterministic_fallback");
        return new(
            BuildDeterministicSummary(items),
            items.Count,
            category,
            false,
            "deterministic-fallback",
            auditEvents);
    }

    /// <summary>Runs prune memory with the default options.</summary>
    /// <returns>The operation result.</returns>
    public Task<MemoryPruneResult> PruneMemoryAsync() => PruneMemoryAsync(false, DefaultPruneDuplicateThreshold);

    /// <summary>Runs prune memory with the default options.</summary>
    /// <param name="apply">The apply value.</param>
    /// <returns>The operation result.</returns>
    public Task<MemoryPruneResult> PruneMemoryAsync(bool apply)
        => PruneMemoryAsync(apply, DefaultPruneDuplicateThreshold);

    /// <summary>Recommends or explicitly applies safe pruning actions. Dry-run is the default.</summary>
    /// <param name="apply">The apply value.</param>
    /// <param name="duplicateThreshold">The duplicateThreshold value.</param>
    /// <returns>The operation result.</returns>
    public async Task<MemoryPruneResult> PruneMemoryAsync(bool apply, double duplicateThreshold)
    {
        var drawers =
            (await _drawerStore.GetAllAsync()).OrderBy(
            static item => item.FiledAt,
            StringComparer.Ordinal).ToList();
        var recommendations =
            BuildPruneRecommendations(
            drawers,
            duplicateThreshold,
            Options.ShortTermContextRetentionDays);
        var auditId = $"memory_prune_{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}";
        var auditEvents =
            new List<string>
            {
            apply ? "prune_apply_explicit" : "prune_dry_run",
            $"prune_audit_id:{auditId}"
            };
        var deleted = new List<string>();
        if (apply)
        {
            var reviewed = drawers.ToDictionary(static drawer => drawer.Id, StringComparer.Ordinal);
            foreach (var recommendation in recommendations.Where(static item => string.Equals(
                item.Action,
                DeleteAction,
                StringComparison.OrdinalIgnoreCase)))
            {
                var drawerId = recommendation.DrawerId;
                var didDelete = await WithDrawerMutationAsync(async () =>
                    await _drawerStore.GetByIdAsync(drawerId) == reviewed[drawerId]
                    && (await DeleteDrawerCoreAsync(drawerId)).Success);
                if (didDelete)
                {
                    deleted.Add(drawerId);
                }
            }
        }

        var result = new MemoryPruneResult(apply, recommendations, deleted, auditEvents, auditId);
        await _writeAheadLog.AppendAsync(
            "memory_prune",
            LogPayload.Create(
            ("apply", apply),
            ("duplicateThreshold", duplicateThreshold),
            ("auditId", auditId)),
            result);
        return result;
    }

    /// <summary>Records a rejected memory without storing its content.</summary>
    /// <param name="content">The candidate used only to report its length.</param>
    /// <param name="classification">The rejection decision.</param>
    /// <param name="auditEvents">The current operation audit events.</param>
    /// <returns>The rejected memory result.</returns>
    private async Task<AutoManageMemoryResult> RejectMemoryAsync(
        string content,
        MemoryClassificationResult classification,
        List<string> auditEvents)
    {
        auditEvents.Add(classification.Reason);
        await _writeAheadLog.AppendAsync(
            "memory_automanage_rejected",
            LogPayload.Create(
                ("CategoryKey", classification.CategoryKey),
                (ReasonKey, classification.Reason),
                ("ContentLength", content.Length)),
            LogPayload.Create(
                ("ShouldStore", classification.ShouldStore),
                (ReasonKey, classification.Reason)));
        return new(false, null, classification, auditEvents, classification.Reason);
    }
}
