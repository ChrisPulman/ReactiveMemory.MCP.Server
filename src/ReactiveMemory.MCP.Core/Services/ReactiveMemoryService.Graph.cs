// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Entities;
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Storage;

namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Implements memory graph operations.</summary>
public sealed partial class ReactiveMemoryService
{
    /// <summary>Creates or updates an explicit tunnel.</summary>
    /// <param name="request">The relationship and its two memory locations.</param>
    /// <returns>The created or updated tunnel.</returns>
    public async Task<CreateTunnelResult> CreateTunnelAsync(CreateTunnelRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sourceSector = request.SourceSector;
        var sourceVault = request.SourceVault;
        var targetSector = request.TargetSector;
        var targetVault = request.TargetVault;
        var tunnelType = request.TunnelType;
        var description = request.Description;
        var createdBy = request.CreatedBy;
        var sourceDrawerId = request.SourceDrawerId;
        var targetDrawerId = request.TargetDrawerId;
        var normalizedSourceSector = SanitizeName(sourceSector, nameof(sourceSector));
        var normalizedSourceVault = SanitizeName(sourceVault, nameof(sourceVault));
        var normalizedTargetSector = SanitizeName(targetSector, nameof(targetSector));
        var normalizedTargetVault = SanitizeName(targetVault, nameof(targetVault));
        var normalizedTunnelType =
            SanitizeName(
            string.IsNullOrWhiteSpace(tunnelType) ? "reference" : tunnelType!,
            nameof(tunnelType));
        var normalizedCreatedBy =
            string.IsNullOrWhiteSpace(createdBy) ? "mcp" : SanitizeSimpleToken(
            createdBy!,
            nameof(createdBy));
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        var tunnelId =
            CreateTunnelId(
            normalizedSourceSector,
            normalizedSourceVault,
            normalizedTargetSector,
            normalizedTargetVault);
        var record = new ExplicitTunnelRecord(
            tunnelId,
            normalizedSourceSector,
            normalizedSourceVault,
            normalizedTargetSector,
            normalizedTargetVault,
            normalizedTunnelType,
            description?.Trim(),
            timestamp,
            normalizedCreatedBy,
            sourceDrawerId,
            targetDrawerId);
        var existing = await _explicitTunnelStore.UpsertAsync(record);
        var result = new CreateTunnelResult(true, record, existing is null ? null : "updated_existing");
        await _writeAheadLog.AppendAsync(
            "create_tunnel",
            LogPayload.Create(
            ("sourceSector", sourceSector),
            ("sourceVault", sourceVault),
            ("targetSector", targetSector),
            ("targetVault", targetVault),
            ("tunnelType", tunnelType),
            ("description", description),
            ("createdBy", createdBy),
            ("sourceDrawerId", sourceDrawerId),
            ("targetDrawerId", targetDrawerId)),
            result);
        return result;
    }

    /// <summary>Lists explicit tunnels.</summary>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public async Task<ExplicitTunnelsResult> ListTunnelsAsync(string? sector)
    {
        var tunnels = await _explicitTunnelStore.GetAllAsync();
        if (string.IsNullOrWhiteSpace(sector))
        {
            return new(tunnels);
        }

        var normalizedSector = SanitizeName(sector, nameof(sector));
        var filtered =
            tunnels
            .Where(tunnel => string.Equals(
                tunnel.SourceSector,
                normalizedSector,
                StringComparison.Ordinal) ||
                string.Equals(
                tunnel.TargetSector,
                normalizedSector,
                StringComparison.Ordinal))
            .ToList();
        return new(filtered, normalizedSector);
    }

    /// <summary>Deletes an explicit tunnel.</summary>
    /// <param name="tunnelId">The tunnelId value.</param>
    /// <returns>The operation result.</returns>
    public async Task<DeleteTunnelResult> DeleteTunnelAsync(string tunnelId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tunnelId);
        var deleted = await _explicitTunnelStore.DeleteAsync(tunnelId);
        var result = deleted
            ? new DeleteTunnelResult(true, tunnelId)
            : new DeleteTunnelResult(false, tunnelId, "Tunnel not found");
        await _writeAheadLog.AppendAsync(
            "delete_tunnel",
            LogPayload.Create(("tunnelId", tunnelId)),
            result);
        return result;
    }

    /// <summary>Follows explicit tunnels from a starting sector/vault.</summary>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public async Task<FollowTunnelsResult> FollowTunnelsAsync(string sector, string vault)
    {
        var normalizedSector = SanitizeName(sector, nameof(sector));
        var normalizedVault = SanitizeName(vault, nameof(vault));
        var allTunnels = await _explicitTunnelStore.GetAllAsync();
        var connectedTunnels =
            allTunnels
            .Where(tunnel =>
                (string.Equals(
                    tunnel.SourceSector,
                    normalizedSector,
                    StringComparison.Ordinal) &&
                    string.Equals(
                    tunnel.SourceVault,
                    normalizedVault,
                    StringComparison.Ordinal)) ||

                    (string.Equals(
                    tunnel.TargetSector,
                    normalizedSector,
                    StringComparison.Ordinal) &&
                    string.Equals(
                    tunnel.TargetVault,
                    normalizedVault,
                    StringComparison.Ordinal)))
            .ToList();

        var linkedDrawers = new List<DrawerRecord>();
        foreach (var tunnel in connectedTunnels)
        {
            if (!string.IsNullOrWhiteSpace(tunnel.SourceDrawerId))
            {
                var drawer = await _drawerStore.GetByIdAsync(tunnel.SourceDrawerId);
                if (drawer is not null)
                {
                    linkedDrawers.Add(drawer);
                }
            }

            if (!string.IsNullOrWhiteSpace(tunnel.TargetDrawerId))
            {
                var drawer = await _drawerStore.GetByIdAsync(tunnel.TargetDrawerId);
                if (drawer is not null)
                {
                    linkedDrawers.Add(drawer);
                }
            }
        }

        var distinctDrawers = linkedDrawers.DistinctBy(static drawer => drawer.Id).ToList();
        return new(normalizedSector, normalizedVault, connectedTunnels, distinctDrawers);
    }

    /// <summary>Writes an agent diary entry.</summary>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="entry">The entry value.</param>
    /// <param name="topic">The topic value.</param>
    /// <returns>The operation result.</returns>
    public Task<DiaryWriteResult> DiaryWriteAsync(string agentName, string entry, string? topic)
        => WithDrawerMutationAsync(() => DiaryWriteCoreAsync(agentName, entry, topic));

    /// <summary>Reads recent diary entries for an agent.</summary>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="lastN">The lastN value.</param>
    /// <returns>The operation result.</returns>
    public async Task<DiaryReadResult> DiaryReadAsync(string agentName, int lastN)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agentName);
        var sector = $"sector_{KnowledgeGraphStore.ToEntityId(agentName)}";
        var allEntries =
            (await _drawerStore.GetAllAsync())
            .Where(drawer => string.Equals(
                drawer.Sector,
                sector,
                StringComparison.Ordinal) &&
                string.Equals(
                drawer.Vault,
                "diary",
                StringComparison.Ordinal))
            .OrderByDescending(static drawer => drawer.FiledAt, StringComparer.Ordinal)
            .ToList();
        var entries =
            allEntries
            .Take(Math.Max(1, lastN))
            .Select(static drawer => new DiaryEntry(
                drawer.Date,
                drawer.FiledAt,
                drawer.Topic ??
                string.Empty,
                drawer.Text))
            .ToList();
        return new(
            agentName,
            entries,
            allEntries.Count,
            entries.Count,
            entries.Count ==
            0 ? "No diary entries yet." : null);
    }

    /// <summary>Gets or updates hook settings.</summary>
    /// <param name="silentSave">The silentSave value.</param>
    /// <param name="desktopToast">The desktopToast value.</param>
    /// <returns>The operation result.</returns>
    public async Task<HookSettingsResult> HookSettingsAsync(bool? silentSave, bool? desktopToast)
    {
        var (resolvedSilentSave, resolvedDesktopToast, updated) = await _hookStateStore.UpdateSettingsAsync(
            silentSave,
            desktopToast);
        var result = new HookSettingsResult(resolvedSilentSave, resolvedDesktopToast, updated);
        if (silentSave.HasValue || desktopToast.HasValue)
        {
            await _writeAheadLog.AppendAsync(
                "hook_settings",
                LogPayload.Create(
                ("silentSave", silentSave),
                ("desktopToast", desktopToast)),
            result);
        }

        return result;
    }

    /// <summary>Acknowledges the latest filed-away checkpoint.</summary>
    /// <returns>The operation result.</returns>
    public async Task<MemoriesFiledAwayResult> MemoriesFiledAwayAsync()
    {
        var checkpoint = await _hookStateStore.AcknowledgeCheckpointAsync();
        if (checkpoint is null)
        {
            return new(false, null, "No checkpoint available.");
        }

        _ = checkpoint.TryGetValue("timestamp", out _);
        _ = checkpoint.TryGetValue("summary", out var summary);
        return new(true, DateTimeOffset.UtcNow.ToString("O"), summary ?? "Checkpoint acknowledged.", checkpoint);
    }

    /// <summary>Looks up a learned entity by name.</summary>
    /// <param name="name">The name value.</param>
    /// <returns>The operation result.</returns>
    public async Task<EntityLookupResult> EntityLookupAsync(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var match = await _entityRegistry.LookupAsync(name);
        return new(match.Name, match.Type, match.Found);
    }

    /// <summary>Lists learned entities collected by prompt reaction and mining.</summary>
    /// <returns>The operation result.</returns>
    public async Task<EntityListResult> EntityListAsync()
    {
        var (people, projects) = await _entityRegistry.ListAsync();
        var peopleResults = people.Select(static item => new ReactiveMemoryEntity(item.Name, item.Type)).ToList();
        var projectResults =
            projects.Select(static item => new ReactiveMemoryEntity(
            item.Name,
            item.Type)).ToList();
        return new(peopleResults, projectResults, peopleResults.Count + projectResults.Count);
    }

    /// <summary>Reinitializes lightweight caches and stores.</summary>
    /// <returns>The operation result.</returns>
    public Task<ReconnectResult> ReconnectAsync()
        => WithDrawerMutationAsync(ReconnectCoreAsync);

    /// <summary>Runs react to prompt with the default options.</summary>
    /// <param name="prompt">The prompt value.</param>
    /// <returns>The operation result.</returns>
    public Task<PromptReactionResult> ReactToPromptAsync(string prompt) =>
        ReactToPromptAsync(
        prompt,
        null,
        null,
        null);

    /// <summary>Runs react to prompt with the default options.</summary>
    /// <param name="prompt">The prompt value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <returns>The operation result.</returns>
    public Task<PromptReactionResult> ReactToPromptAsync(
        string prompt,
        string? agentName) =>
        ReactToPromptAsync(
        prompt,
        agentName,
        null,
        null);

    /// <summary>Runs react to prompt with the default options.</summary>
    /// <param name="prompt">The prompt value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public Task<PromptReactionResult> ReactToPromptAsync(
        string prompt,
        string? agentName,
        string? sector) =>
        ReactToPromptAsync(
        prompt,
        agentName,
        sector,
        null);

    /// <summary>
    /// Reacts to a user prompt by recalling memories, learning entities, and checkpointing prompt context.
    /// </summary>
    /// <param name="prompt">The prompt value.</param>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public async Task<PromptReactionResult> ReactToPromptAsync(
        string prompt,
        string? agentName,
        string? sector,
        string? vault)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prompt);
        var normalizedPrompt = SanitizeContent(prompt);
        var resolvedAgent = string.IsNullOrWhiteSpace(agentName) ? Options.DefaultAgentName : agentName!;
        var resolvedSector =
            string.IsNullOrWhiteSpace(sector) ? Options.PromptSector : SanitizeName(
            sector!,
            nameof(sector));
        var resolvedVault =
            string.IsNullOrWhiteSpace(vault) ? Options.PromptVault : SanitizeName(
            vault!,
            nameof(vault));
        var duplicate = await CheckDuplicateAsync(normalizedPrompt, Options.PromptDuplicateThreshold);
        var related =
            await SearchAsync(
            normalizedPrompt,
            Math.Max(
            1,
            Options.PromptRelatedMemoryLimit),
            null,
            null);
        var detection = EntityDetector.Detect(normalizedPrompt);
        if (Options.PromptEntityLearningEnabled)
        {
            await _entityRegistry.LearnAsync(detection);
        }

        var (addResult, promptStored) = await StorePromptAsync(
            duplicate,
            (resolvedSector, resolvedVault),
            normalizedPrompt,
            resolvedAgent);
        var checkpointSummary =
            $"Prompt filed for {resolvedAgent}: {(promptStored ? "stored" : "matched existing")} " +
            $"({addResult.DrawerId})";
        await WritePromptCheckpointAsync(
            resolvedAgent,
            addResult.DrawerId,
            checkpointSummary,
            duplicate.IsDuplicate,
            related.Results.Count,
            (normalizedPrompt, resolvedSector, resolvedVault));
        return new(
            resolvedAgent,
            promptStored,
            addResult.DrawerId,
            duplicate.IsDuplicate,
            related.Results,
            detection.People,
            detection.Projects,
            detection.Uncertain,
            checkpointSummary);
    }

    /// <summary>Persists the prompt checkpoint and compact audit event.</summary>
    /// <param name="agent">The agent that submitted the prompt.</param>
    /// <param name="drawerId">The stored or reused memory identifier.</param>
    /// <param name="checkpointSummary">The checkpoint description.</param>
    /// <param name="duplicate">Whether the prompt matched existing memory.</param>
    /// <param name="relatedCount">The number of recalled memories.</param>
    /// <param name="location">The prompt and its filing location.</param>
    /// <returns>The asynchronous checkpoint operation.</returns>
    private async Task WritePromptCheckpointAsync(
        string agent,
        string drawerId,
        string checkpointSummary,
        bool duplicate,
        int relatedCount,
        (string Prompt, string Sector, string Vault) location)
    {
        await _hookStateStore.WriteCheckpointAsync(new Dictionary<string, string?>
        {
            ["timestamp"] = DateTimeOffset.UtcNow.ToString("O"),
            [AgentKey] = agent,
            [DrawerIdKey] = drawerId,
            ["summary"] = checkpointSummary,
            ["duplicate"] = duplicate.ToString(),
        });
        await _writeAheadLog.AppendAsync(
            "react_to_prompt",
            LogPayload.Create(
                ("prompt", location.Prompt),
                ("agentName", agent),
                (SectorKey, location.Sector),
                (VaultKey, location.Vault)),
            LogPayload.Create(
                (DrawerIdKey, drawerId),
                ("duplicate", duplicate),
                ("relatedCount", relatedCount)));
    }

    /// <summary>Stores a new prompt or reuses the first duplicate match.</summary>
    /// <param name="duplicate">The previously checked duplicate result.</param>
    /// <param name="location">The target sector and vault.</param>
    /// <param name="prompt">The normalized prompt text.</param>
    /// <param name="agent">The submitting agent.</param>
    /// <returns>The selected drawer and whether it was newly stored.</returns>
    private async Task<(AddDrawerResult Result, bool Stored)> StorePromptAsync(
        DuplicateCheckResult duplicate,
        (string Sector, string Vault) location,
        string prompt,
        string agent)
    {
        if (duplicate.IsDuplicate && duplicate.Matches.Count > 0)
        {
            var match = duplicate.Matches[0];
            return (new(true, match.DrawerId, match.Sector, match.Vault, "already_exists"), false);
        }

        var result = await AddDrawerAsync(location.Sector, location.Vault, prompt, "prompt", agent);
        return (result, result.Reason is null);
    }
}
