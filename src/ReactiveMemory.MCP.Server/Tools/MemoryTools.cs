// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using ModelContextProtocol.Server;
using ReactiveMemory.MCP.Core.Mining;
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Services;
using ReactiveMemory.MCP.Core.Tools;
using ReactiveMemory.MCP.Server.Serialization;

namespace ReactiveMemory.MCP.Server.Tools;

/// <summary>MCP tools for ReactiveMemory operations.</summary>
[McpServerToolType]
internal sealed partial class MemoryTools
{
    /// <summary>Executes the core status operation for the instance-discovered tool.</summary>
    private readonly Func<ReactiveMemoryService, Task<StatusResult>> _status = ReactiveMemoryTools.StatusAsync;

    /// <summary>Executes the LocalModelStatus operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_local_model_status")]
    [Description("Optional local model/NPU runtime status; safe when ONNX Runtime and model files are absent")]
    internal static string LocalModelStatus(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(ReactiveMemoryTools.LocalModelStatus(service));
    }

    /// <summary>Executes the ListSectorsAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_list_sectors")]
    [Description("List all sectors with drawer counts")]
    internal static async Task<string> ListSectorsAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.ListSectorsAsync(service));
    }

    /// <summary>Executes the ListVaultsAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    [McpServerTool(Name = "reactivememory_list_vaults")]
    [Description("List vaults within a sector (or all vaults if no sector given)")]
    internal static async Task<string> ListVaultsAsync(
        ReactiveMemoryService service,
        [Description("Optional sector filter.")] string? sector = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.ListVaultsAsync(service, sector));
    }

    /// <summary>Executes the GetTaxonomyAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_get_taxonomy")]
    [Description("Full taxonomy: sector → vault → drawer count")]
    internal static async Task<string> GetTaxonomyAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.GetTaxonomyAsync(service));
    }

    /// <summary>Executes the GetAaakSpecAsync operation.</summary>
    /// <returns>The operation result.</returns>
    [McpServerTool(Name = "reactivememory_get_aaak_spec")]
    [Description("Get the AAAK dialect specification")]
    internal static Task<string> GetAaakSpecAsync() => Task.FromResult(ReactiveMemoryTools.AaakSpec);

    /// <summary>Executes the SearchAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    [McpServerTool(Name = "reactivememory_search")]
    [Description("Semantic search with optional sector and vault filters")]
    internal static async Task<string> SearchAsync(
        ReactiveMemoryService service,
        string query,
        int limit = 5,
        string? sector = null,
        string? vault = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.SearchAsync(service, query, limit, sector, vault));
    }

    /// <summary>Executes the SearchRelaysAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    [McpServerTool(Name = "reactivememory_search_relays")]
    [Description("Search compact relays/closets for routing and topical hints")]
    internal static async Task<string> SearchRelaysAsync(
        ReactiveMemoryService service,
        string query,
        int limit = 5,
        string? sector = null,
        string? vault = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.SearchRelaysAsync(service, query, limit, sector, vault));
    }

    /// <summary>Executes the GetContextPackAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="maxItems">The maxItems value.</param>
    /// <param name="maxCharacters">The maxCharacters value.</param>
    /// <param name="searchLimitPerSource">The searchLimitPerSource value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    [McpServerTool(Name = "reactivememory_context_pack")]
    [Description("Retrieve a compact cross-project context pack from relay and semantic search in one bounded request")]
    internal static async Task<string> GetContextPackAsync(
        ReactiveMemoryService service,
        string query,
        int maxItems = 8,
        int maxCharacters = 6000,
        int searchLimitPerSource = 12,
        string? sector = null,
        string? vault = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.GetContextPackAsync(
            service,
            query,
            new(maxItems, maxCharacters, searchLimitPerSource),
            sector,
            vault,
            CancellationToken.None));
    }

    /// <summary>Executes the CatalogProject operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="catalog">The catalog value.</param>
    /// <param name="projectRoot">The projectRoot value.</param>
    /// <param name="configPath">The configPath value.</param>
    /// <param name="timeoutSeconds">The timeoutSeconds value.</param>
    /// <param name="maxFileSizeBytes">The maxFileSizeBytes value.</param>
    [McpServerTool(Name = "reactivememory_catalog_project")]
    [Description("Queue incremental project catalog creation on a bounded background worker and return immediately")]
    internal static string CatalogProject(
        ProjectCatalogService catalog,
        string projectRoot,
        string configPath,
        int? timeoutSeconds = null,
        long? maxFileSizeBytes = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var request = new ProjectCatalogRequest(projectRoot, configPath)
        {
            Timeout = timeoutSeconds is null ? null : TimeSpan.FromSeconds(timeoutSeconds.Value),
            MaxFileSizeBytes = maxFileSizeBytes,
        };
        return JsonOutput.Serialize(catalog.TryEnqueue(request));
    }

    /// <summary>Executes the ProjectCatalogStatus operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="catalog">The catalog value.</param>
    /// <param name="jobId">The jobId value.</param>
    [McpServerTool(Name = "reactivememory_catalog_status")]
    [Description("Get the latest status of a background project catalog job")]
    internal static string ProjectCatalogStatus(ProjectCatalogService catalog, string jobId)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (!Guid.TryParse(jobId, out var parsedJobId))
        {
            return JsonOutput.Serialize(new ProjectCatalogStatusResult(false, null, "The job ID is not a valid GUID."));
        }

        var result = catalog.TryGetJob(parsedJobId, out var job)
            ? new ProjectCatalogStatusResult(true, job)
            : new(false, null, "The catalog job was not found or its completed status expired.");
        return JsonOutput.Serialize(result);
    }

    /// <summary>Executes the CancelProjectCatalog operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="catalog">The catalog value.</param>
    /// <param name="jobId">The jobId value.</param>
    [McpServerTool(Name = "reactivememory_catalog_cancel")]
    [Description("Cancel a queued or running background project catalog job")]
    internal static string CancelProjectCatalog(ProjectCatalogService catalog, string jobId)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (!Guid.TryParse(jobId, out var parsedJobId))
        {
            return JsonOutput.Serialize(
                new ProjectCatalogCancelResult(false, Guid.Empty, "The job ID is not a valid GUID."));
        }

        var result = catalog.Cancel(parsedJobId)
            ? new ProjectCatalogCancelResult(true, parsedJobId)
            : new(false, parsedJobId, "The job was not found or is already terminal.");
        return JsonOutput.Serialize(result);
    }

    /// <summary>Executes the CheckDuplicateAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="threshold">The threshold value.</param>
    [McpServerTool(Name = "reactivememory_check_duplicate")]
    [Description("Check whether content already exists in the core")]
    internal static async Task<string> CheckDuplicateAsync(
        ReactiveMemoryService service,
        string content,
        double threshold = 0.9)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.CheckDuplicateAsync(service, content, threshold));
    }

    /// <summary>Executes the ClassifyMemoryAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    [McpServerTool(Name = "reactivememory_memory_classify")]
    [Description("Classify a message as preference, long-term fact, short-term context, irrelevant, or "
        + "sensitive/do-not-store")]
    internal static async Task<string> ClassifyMemoryAsync(ReactiveMemoryService service, string content)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.ClassifyMemoryAsync(service, content));
    }

    /// <summary>Executes the ShouldStoreMemoryAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    [McpServerTool(Name = "reactivememory_memory_should_store")]
    [Description("Return a conservative should-store decision without writing memory")]
    internal static async Task<string> ShouldStoreMemoryAsync(ReactiveMemoryService service, string content)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.ShouldStoreMemoryAsync(service, content));
    }

    /// <summary>Executes the AddMemoryAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    [McpServerTool(Name = "reactivememory_memory_add")]
    [Description("memory.add alias: classify content, reject sensitive/irrelevant input, then store with "
        + "category/vector metadata")]
    internal static async Task<string> AddMemoryAsync(
        ReactiveMemoryService service,
        string content,
        string? agentName = null,
        string? sector = null,
        string? vault = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.AddMemoryAsync(
            service,
            content,
            agentName,
            sector,
            vault));
    }

    /// <summary>Executes the GetRelevantMemoryAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="category">The category value.</param>
    [McpServerTool(Name = "reactivememory_memory_get_relevant")]
    [Description("memory.getRelevant alias: semantic search over managed memories")]
    internal static async Task<string> GetRelevantMemoryAsync(
        ReactiveMemoryService service,
        string query,
        int limit = 5,
        MemoryClassificationCategory? category = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.GetRelevantMemoryAsync(service, query, limit, category));
    }

    /// <summary>Executes the SummariseMemoriesAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="memories">The memories value.</param>
    /// <param name="category">The category value.</param>
    [McpServerTool(Name = "reactivememory_memory_summarise")]
    [Description("memory.summarise alias: summarise memories using optional local model or deterministic fallback")]
    internal static async Task<string> SummariseMemoriesAsync(
        ReactiveMemoryService service,
        string[] memories,
        MemoryClassificationCategory? category = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.SummariseMemoriesAsync(service, memories, category));
    }

    /// <summary>Executes the PruneMemoryAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="apply">The apply value.</param>
    /// <param name="duplicateThreshold">The duplicateThreshold value.</param>
    [McpServerTool(Name = "reactivememory_memory_prune")]
    [Description("memory.prune alias: recommend safe pruning by default; delete only when apply is true")]
    internal static async Task<string> PruneMemoryAsync(
        ReactiveMemoryService service,
        bool apply = false,
        double duplicateThreshold = 0.92)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.PruneMemoryAsync(service, apply, duplicateThreshold));
    }

    /// <summary>Executes the AutoManageMemoryAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="summariseIfLarge">The summariseIfLarge value.</param>
    /// <param name="prune">The prune value.</param>
    [McpServerTool(Name = "reactivememory_memory_automanage")]
    [Description("memory.automanage alias: classify -> skip sensitive/irrelevant -> embed/store -> "
        + "summarise-if-large -> prune recommendations")]
    internal static async Task<string> AutoManageMemoryAsync(
        ReactiveMemoryService service,
        string content,
        string? agentName = null,
        string? sector = null,
        string? vault = null,
        bool summariseIfLarge = true,
        bool prune = true)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.AutoManageMemoryAsync(
            service,
            content,
            agentName,
            sector,
            vault,
            summariseIfLarge,
            prune));
    }

    /// <summary>Executes the MigrateLegacyStorageAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="apply">The apply value.</param>
    [McpServerTool(Name = "reactivememory_migrate_legacy_storage")]
    [Description("Dry-run or apply a backward-compatible repair of missing, stale, or legacy vector indexes")]
    internal static async Task<string> MigrateLegacyStorageAsync(ReactiveMemoryService service, bool apply = false)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.MigrateLegacyStorageAsync(service, apply));
    }

    /// <summary>Executes the AddDrawerAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="sourceFile">The sourceFile value.</param>
    /// <param name="addedBy">The addedBy value.</param>
    [McpServerTool(Name = "reactivememory_add_drawer")]
    [Description("File verbatim content into the core")]
    internal static async Task<string> AddDrawerAsync(
        ReactiveMemoryService service,
        string sector,
        string vault,
        string content,
        string? sourceFile = null,
        string? addedBy = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.AddDrawerAsync(
            service,
            sector,
            vault,
            content,
            sourceFile,
            addedBy));
    }

    /// <summary>Executes the DeleteDrawerAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="drawerId">The drawerId value.</param>
    [McpServerTool(Name = "reactivememory_delete_drawer")]
    [Description("Delete a drawer by ID")]
    internal static async Task<string> DeleteDrawerAsync(ReactiveMemoryService service, string drawerId)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.DeleteDrawerAsync(service, drawerId));
    }

    /// <summary>Executes the GetDrawerAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="drawerId">The drawerId value.</param>
    [McpServerTool(Name = "reactivememory_get_drawer")]
    [Description("Fetch a single drawer by ID")]
    internal static async Task<string> GetDrawerAsync(ReactiveMemoryService service, string drawerId)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.GetDrawerAsync(service, drawerId));
    }

    /// <summary>Executes the ListDrawersAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="offset">The offset value.</param>
    [McpServerTool(Name = "reactivememory_list_drawers")]
    [Description("List drawers with optional sector/vault filters and paging")]
    internal static async Task<string> ListDrawersAsync(
        ReactiveMemoryService service,
        string? sector = null,
        string? vault = null,
        int limit = 20,
        int offset = 0)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.ListDrawersAsync(service, sector, vault, limit, offset));
    }

    /// <summary>Executes the UpdateDrawerAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="drawerId">The drawerId value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    [McpServerTool(Name = "reactivememory_update_drawer")]
    [Description("Update drawer content and/or filing location")]
    internal static async Task<string> UpdateDrawerAsync(
        ReactiveMemoryService service,
        string drawerId,
        string? content = null,
        string? sector = null,
        string? vault = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.UpdateDrawerAsync(
            service,
            drawerId,
            content,
            sector,
            vault));
    }

    /// <summary>Executes the DiaryWriteAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="entry">The entry value.</param>
    /// <param name="topic">The topic value.</param>
    [McpServerTool(Name = "reactivememory_diary_write")]
    [Description("Write an agent diary entry")]
    internal static async Task<string> DiaryWriteAsync(
        ReactiveMemoryService service,
        string agentName,
        string entry,
        string? topic = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.DiaryWriteAsync(service, agentName, entry, topic));
    }

    /// <summary>Executes the DiaryReadAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="lastN">The lastN value.</param>
    [McpServerTool(Name = "reactivememory_diary_read")]
    [Description("Read an agent diary")]
    internal static async Task<string> DiaryReadAsync(ReactiveMemoryService service, string agentName, int lastN = 10)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.DiaryReadAsync(service, agentName, lastN));
    }

    /// <summary>Executes the HookSettingsAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="silentSave">The silentSave value.</param>
    /// <param name="desktopToast">The desktopToast value.</param>
    [McpServerTool(Name = "reactivememory_hook_settings")]
    [Description("Get or update hook/checkpoint behavior settings")]
    internal static async Task<string> HookSettingsAsync(
        ReactiveMemoryService service,
        bool? silentSave = null,
        bool? desktopToast = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.HookSettingsAsync(service, silentSave, desktopToast));
    }

    /// <summary>Executes the MemoriesFiledAwayAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_memories_filed_away")]
    [Description("Acknowledge the latest silent checkpoint summary")]
    internal static async Task<string> MemoriesFiledAwayAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.MemoriesFiledAwayAsync(service));
    }

    /// <summary>Executes the EntityLookupAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="name">The name value.</param>
    [McpServerTool(Name = "reactivememory_entities_lookup")]
    [Description("Lookup a person or project learned by prompt reaction")]
    internal static async Task<string> EntityLookupAsync(ReactiveMemoryService service, string name)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.EntityLookupAsync(service, name));
    }

    /// <summary>Executes the EntityListAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_entities_list")]
    [Description("List all people and projects learned by prompt reaction")]
    internal static async Task<string> EntityListAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.EntityListAsync(service));
    }

    /// <summary>Executes the ReconnectAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_reconnect")]
    [Description("Reinitialize local stores after external modifications")]
    internal static async Task<string> ReconnectAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.ReconnectAsync(service));
    }

    /// <summary>Executes the ReactToPromptAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    /// <param name="prompt">The prompt value.</param>
    /// <param name="agentName">The agentName value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    [McpServerTool(Name = "reactivememory_react_to_prompt")]
    [Description("React to the current user prompt: recall related memories, learn entities, and "
        + "checkpoint prompt context")]
    internal static async Task<string> ReactToPromptAsync(
        ReactiveMemoryService service,
        string prompt,
        string? agentName = null,
        string? sector = null,
        string? vault = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await ReactiveMemoryTools.ReactToPromptAsync(
            service,
            prompt,
            agentName,
            sector,
            vault));
    }

    /// <summary>Executes the StatusAsync operation.</summary>
    /// <returns>The operation result.</returns>
    /// <param name="service">The service value.</param>
    [McpServerTool(Name = "reactivememory_status")]
    [Description("Core overview — total drawers, sector and vault counts")]
    internal async Task<string> StatusAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return JsonOutput.Serialize(await _status(service));
    }
}
