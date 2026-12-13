// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Abstractions;
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Storage;

namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Implements memory mutations operations.</summary>
public sealed partial class ReactiveMemoryService
{
    /// <summary>Deletes a drawer and clears its indexes while holding the mutation gate.</summary>
    /// <param name="drawerId">The drawer to delete.</param>
    /// <returns>The deletion result.</returns>
    private async Task<DeleteDrawerResult> DeleteDrawerCoreAsync(string drawerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(drawerId);
        var deleted = await _drawerStore.DeleteAsync(drawerId);
        await _vectorStore.DeleteAsync(drawerId);
        await _relayVectorStore.DeleteAsync(drawerId);
        var result = deleted
            ? new DeleteDrawerResult(true, drawerId)
            : new DeleteDrawerResult(false, drawerId, "Entry not found");
        await _writeAheadLog.AppendAsync(
            "delete_drawer",
            LogPayload.Create((DrawerIdKey, drawerId)),
            result);
        return result;
    }

    /// <summary>Updates the current drawer and its indexes while holding the mutation gate.</summary>
    /// <param name="drawerId">The drawer to update.</param>
    /// <param name="content">The optional replacement text.</param>
    /// <param name="sector">The optional replacement sector.</param>
    /// <param name="vault">The optional replacement vault.</param>
    /// <returns>The update result.</returns>
    private async Task<UpdateDrawerResult> UpdateDrawerCoreAsync(
        string drawerId,
        string? content,
        string? sector,
        string? vault)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(drawerId);
        if (content is null && sector is null && vault is null)
        {
            return new(false, drawerId, null, "At least one field must be supplied.");
        }

        var existing = await _drawerStore.GetByIdAsync(drawerId);
        if (existing is null)
        {
            return new(false, drawerId, null, "Drawer not found");
        }

        var updated = existing with
        {
            Text = content is null ? existing.Text : SanitizeContent(content),
            Sector = sector is null ? existing.Sector : SanitizeName(sector, nameof(sector)),
            Vault = vault is null ? existing.Vault : SanitizeName(vault, nameof(vault)),
        };

        await _drawerStore.UpdateAsync(updated);
        await UpsertDrawerVectorAsync(updated);
        await UpsertRelayAsync(updated);
        var result = new UpdateDrawerResult(true, drawerId, updated);
        await _writeAheadLog.AppendAsync(
            "update_drawer",
            LogPayload.Create(
            (DrawerIdKey, drawerId),
            ("content", content),
            (SectorKey, sector),
            (VaultKey, vault)),
            result);
        return result;
    }

    /// <summary>Writes a diary entry and indexes it while holding the mutation gate.</summary>
    /// <param name="agentName">The diary owner.</param>
    /// <param name="entry">The diary text.</param>
    /// <param name="topic">The optional topic.</param>
    /// <returns>The diary write result.</returns>
    private async Task<DiaryWriteResult> DiaryWriteCoreAsync(string agentName, string entry, string? topic)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agentName);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry);

        var timestamp = DateTimeOffset.UtcNow;
        var sector = $"sector_{KnowledgeGraphStore.ToEntityId(agentName)}";
        var normalizedTopic = string.IsNullOrWhiteSpace(topic) ? "general" : SanitizeName(topic!, nameof(topic));
        var entryId =
            $"diary_{KnowledgeGraphStore.ToEntityId(agentName)}_" +
            $"{timestamp:yyyyMMddHHmmssfff}_{Guid.CreateVersion7():N}";
        var record = new DrawerRecord(
            entryId,
            SanitizeContent(entry),
            sector,
            "diary",
            "agent-diary",
            "mcp",
            timestamp.ToString("O"),
            timestamp.ToString("yyyy-MM-dd"),
            "relay_diary",
            normalizedTopic,
            "diary_entry",
            agentName);
        await _drawerStore.AddAsync(record);
        await UpsertDrawerVectorAsync(record);
        await UpsertRelayAsync(record);
        var result = new DiaryWriteResult(true, entryId, agentName, normalizedTopic, timestamp.ToString("O"));
        await _hookStateStore.WriteCheckpointAsync(new Dictionary<string, string?>
        {
            ["timestamp"] = timestamp.ToString("O"),
            [AgentKey] = agentName,
            [DrawerIdKey] = entryId,
            ["summary"] = $"Diary saved for {agentName} ({normalizedTopic})",
        });
        await _writeAheadLog.AppendAsync(
            "diary_write",
            LogPayload.Create(
            ("agentName", agentName),
            ("entry", entry),
            (TopicKey, normalizedTopic)),
            result);
        return result;
    }

    /// <summary>Reloads stores without interleaving with a drawer update.</summary>
    /// <returns>The reconnection result.</returns>
    private async Task<ReconnectResult> ReconnectCoreAsync()
    {
        await _vectorStore.InitializeAsync();
        await _relayVectorStore.InitializeAsync();
        await _explicitTunnelStore.InitializeAsync();
        await _hookStateStore.InitializeAsync();
        await _entityRegistry.InitializeAsync();
        return new(true, "ReactiveMemory stores reinitialized successfully.");
    }

    /// <summary>Runs a drawer mutation without interleaving changes to the indexes.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="mutation">The operation to run.</param>
    /// <returns>The operation result.</returns>
    private async Task<T> WithDrawerMutationAsync<T>(Func<Task<T>> mutation)
    {
        await _drawerMutationGate.WaitAsync();
        try
        {
            return await mutation();
        }
        finally
        {
            _ = _drawerMutationGate.Release();
        }
    }

    /// <summary>Documents the AddDrawerCoreAsync member.</summary>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="sourceFile">The sourceFile value.</param>
    /// <param name="addedBy">The addedBy value.</param>
    /// <param name="classificationCategory">The classificationCategory value.</param>
    /// <returns>The operation result.</returns>
    private async Task<AddDrawerResult> AddDrawerCoreAsync(
        string sector,
        string vault,
        string content,
        string? sourceFile,
        string? addedBy,
        MemoryClassificationCategory? classificationCategory)
    {
        var timestamp = DateTimeOffset.UtcNow;
        var normalizedSector = SanitizeName(sector, nameof(sector));
        var normalizedVault = SanitizeName(vault, nameof(vault));
        var normalizedContent = SanitizeContent(content);
        var normalizedSourceFile = string.IsNullOrWhiteSpace(sourceFile) ? "?" : sourceFile!;
        var normalizedAddedBy = string.IsNullOrWhiteSpace(addedBy) ? "mcp" : addedBy!;
        var categoryKey = classificationCategory is null ? null : ToCategoryKey(classificationCategory.Value);
        var legacyId = CreateEntryId(normalizedSector, normalizedVault, normalizedContent, legacy: true);
        if (await _drawerStore.GetByIdAsync(legacyId) is { } legacy
            &&
            (legacy.Sector, legacy.Vault, legacy.Text) ==
                (normalizedSector, normalizedVault, normalizedContent))
        {
            return new(true, legacy.Id, legacy.Sector, legacy.Vault, "already_exists");
        }

        var entryId = CreateEntryId(normalizedSector, normalizedVault, normalizedContent, legacy: false);
        var entry = new DrawerRecord(
            entryId,
            normalizedContent,
            normalizedSector,
            normalizedVault,
            normalizedSourceFile,
            normalizedAddedBy,
            timestamp.ToString("O"),
            timestamp.ToString("yyyy-MM-dd"),
            null,
            categoryKey,
            classificationCategory is null ? null : "memory",
            null,
            0,
            categoryKey);

        var existing = await _drawerStore.AddAsync(entry);
        var stored = existing ?? entry;
        if (existing is not null)
        {
            return new(true, stored.Id, stored.Sector, stored.Vault, "already_exists");
        }

        await UpsertDrawerVectorAsync(stored);
        await UpsertRelayAsync(stored);
        var result = new AddDrawerResult(true, stored.Id, stored.Sector, stored.Vault);
        await _writeAheadLog.AppendAsync(
            "add_drawer",
            LogPayload.Create(
            (SectorKey, normalizedSector),
            (VaultKey, normalizedVault),
            ("content", normalizedContent),
            ("sourceFile", sourceFile),
            ("addedBy", addedBy),
            ("classificationCategory", categoryKey)),
            result);
        return result;
    }

    /// <summary>Lists drawers with optional filters and paging.</summary>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="offset">The offset value.</param>
    /// <returns>The operation result.</returns>
    private async Task<DrawerListResult> ListDrawersCoreAsync(string? sector, string? vault, int limit, int offset)
    {
        var entries = await _drawerStore.GetAllAsync();
        var boundedLimit = Math.Clamp(limit, 1, MaximumDrawerListLimit);
        var boundedOffset = Math.Max(0, offset);
        var filtered = entries
            .Where(drawer => (sector is null || string.Equals(drawer.Sector, sector, StringComparison.Ordinal))
                && (vault is null || string.Equals(drawer.Vault, vault, StringComparison.Ordinal)))
            .OrderByDescending(static drawer => drawer.FiledAt, StringComparer.Ordinal)
            .ToList();
        var page = filtered.Skip(boundedOffset).Take(boundedLimit).ToList();
        return new(page, filtered.Count, boundedLimit, boundedOffset, sector, vault);
    }

    /// <summary>Documents the TryRunAutomaticPruneAsync member.</summary>
    /// <returns>The operation result.</returns>
    private async Task<(MemoryPruneResult? Result, string AuditEvent)> TryRunAutomaticPruneAsync()
    {
        if (Interlocked.CompareExchange(ref _automaticPruneRunning, 1, 0) != 0)
        {
            return (null, "prune_skipped:already_running");
        }

        try
        {
            var now = DateTimeOffset.UtcNow;
            if (now < _nextAutomaticPruneUtc)
            {
                return (null, "prune_skipped:cadence");
            }

            var result = await PruneMemoryAsync(apply: false);
            _nextAutomaticPruneUtc = now.AddMinutes(Math.Max(0, Options.AutoManagePruneIntervalMinutes));
            return (result, "prune_checked:dry_run");
        }
        finally
        {
            Volatile.Write(ref _automaticPruneRunning, 0);
        }
    }

    /// <summary>
    /// Inspects legacy vector indexes and optionally reconciles them with the drawer source of truth.
    /// </summary>
    /// <param name="apply">
    /// Whether detected vector upgrades should be persisted. The default is a non-destructive dry run.
    /// </param>
    /// <returns>A compatibility and migration summary.</returns>
    private Task<StorageMigrationResult> MigrateLegacyStorageCoreAsync(bool apply)
    {
        if (_vectorStore is not IVectorStoreMigration drawerMigration ||
            _relayVectorStore is not IVectorStoreMigration relayMigration)
        {
            var empty = new VectorStoreMigrationSummary(0, 0, 0, 0, 0, 0, 0);
            return Task.FromResult(new StorageMigrationResult(
                !apply,
                0,
                empty,
                empty,
                "Drawer JSON and the SQLite knowledge graph remain unchanged.",
                false,
                "The configured vector stores do not expose the optional migration capability."));
        }

        var migrator = new LegacyStorageMigrator(_drawerStore, drawerMigration, relayMigration);
        return migrator.MigrateAsync(apply);
    }

    /// <summary>Documents the UpsertDrawerVectorAsync member.</summary>
    /// <param name="entry">The entry value.</param>
    /// <returns>The operation result.</returns>
    private async Task UpsertDrawerVectorAsync(DrawerRecord entry) => await _vectorStore.UpsertAsync(new(
            entry.Id,
            entry.Text,
            new Dictionary<string, string?>
            {
                [SectorKey] = entry.Sector,
                [VaultKey] = entry.Vault,
                ["source_file"] = entry.SourceFile,
                ["added_by"] = entry.AddedBy,
                ["date"] = entry.Date,
                ["relay"] = entry.Relay,
                [TopicKey] = entry.Topic,
                ["type"] = entry.Type,
                [AgentKey] = entry.Agent,
                ["classification_category"] = entry.ClassificationCategory,
            }));

    /// <summary>Documents the UpsertRelayAsync member.</summary>
    /// <param name="entry">The entry value.</param>
    /// <returns>The operation result.</returns>
    private async Task UpsertRelayAsync(DrawerRecord entry)
    {
        var relayContent = BuildRelayContent(entry);
        await _relayVectorStore.UpsertAsync(new(
            entry.Id,
            relayContent,
            new Dictionary<string, string?>
            {
                [SectorKey] = entry.Sector,
                [VaultKey] = entry.Vault,
                ["source_file"] = entry.SourceFile,
                ["relay"] = entry.Relay,
                [TopicKey] = entry.Topic,
                ["type"] = entry.Type,
                [AgentKey] = entry.Agent,
                ["classification_category"] = entry.ClassificationCategory,
            }));
    }

    /// <summary>Reuses normalized content and term frequencies during a prune scan.</summary>
    private sealed class PruneText
    {
        /// <summary>Counts each term so repeated terms receive their original lexical weight.</summary>
        private readonly Dictionary<string, int> _frequencies = [with(StringComparer.Ordinal)];

        /// <summary>Stores the denominator of the directional overlap score.</summary>
        private readonly int _termCount;

        /// <summary>Initializes a new instance of the <see cref="PruneText"/> class.</summary>
        /// <param name="normalized">The normalized memory text.</param>
        public PruneText(string normalized)
        {
            Normalized = normalized;
            var terms = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            _termCount = terms.Length;
            foreach (var term in terms)
            {
                _frequencies[term] = _frequencies.GetValueOrDefault(term) + 1;
            }
        }

        /// <summary>Gets the memory text used for exact and substring matches.</summary>
        public string Normalized { get; }

        /// <summary>Returns the stronger of the two directional lexical scores.</summary>
        /// <param name="other">The other memory to compare.</param>
        /// <returns>The score used by pruning.</returns>
        public double SymmetricScore(PruneText other)
        {
            if (string.Equals(Normalized, other.Normalized, StringComparison.Ordinal))
            {
                return 1;
            }

            if (_termCount == 0 || other._termCount == 0)
            {
                return 0;
            }

            if (Normalized.Contains(
                other.Normalized,
                StringComparison.Ordinal) ||
                other.Normalized.Contains(
                Normalized,
                StringComparison.Ordinal))
            {
                return ContainedQuerySimilarity;
            }

            var matched = 0;
            var otherMatched = 0;
            foreach (var (term, count) in _frequencies)
            {
                if (other._frequencies.TryGetValue(term, out var otherCount))
                {
                    matched += count;
                    otherMatched += otherCount;
                }
            }

            return Math.Round(
                Math.Max(
                (double)matched /
                _termCount,
                (double)otherMatched /
                other._termCount),
                SimilarityDecimalPlaces);
        }
    }
}
