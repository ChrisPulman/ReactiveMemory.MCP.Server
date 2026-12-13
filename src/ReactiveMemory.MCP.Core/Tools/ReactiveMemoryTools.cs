// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Constants;
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Services;

namespace ReactiveMemory.MCP.Core.Tools;

/// <summary>Tool-shaped façade used by tests and the MCP server layer.</summary>
public static partial class ReactiveMemoryTools
{
    /// <summary>Default semantic recall result count.</summary>
    private const int DefaultSearchLimit = 5;

    /// <summary>Default duplicate similarity requirement.</summary>
    private const double DefaultDuplicateThreshold = 0.9;

    /// <summary>Default near-duplicate pruning threshold.</summary>
    private const double DefaultPruneThreshold = 0.92;

    /// <summary>Default number of listed drawers.</summary>
    private const int DefaultDrawerListLimit = 20;

    /// <summary>Default number of returned diary entries.</summary>
    private const int DefaultDiaryLimit = 10;

    /// <summary>Default vault traversal depth.</summary>
    private const int DefaultTraversalHops = 2;

    /// <summary>Gets documents the AaakSpec member.</summary>
    public static string AaakSpec => ProtocolConstants.AaakSpec;

    /// <summary>Documents the StatusAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static Task<StatusResult> StatusAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.StatusAsync();
    }

    /// <summary>Documents the LocalModelStatus member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static LocalModelStatusResult LocalModelStatus(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.LocalModelStatus();
    }

    /// <summary>Documents the ListSectorsAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static Task<SectorsResult> ListSectorsAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ListSectorsAsync();
    }

    /// <summary>Runs list vaults with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <returns>The operation result.</returns>
    public static Task<VaultsResult> ListVaultsAsync(ReactiveMemoryService service) =>
            ListVaultsAsync(
            service,
            null);

    /// <summary>Documents the ListVaultsAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "sector">The sector value.</param>
    public static Task<VaultsResult> ListVaultsAsync(ReactiveMemoryService service, string? sector)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ListVaultsAsync(sector);
    }

    /// <summary>Documents the GetTaxonomyAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static Task<TaxonomyResult> GetTaxonomyAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.GetTaxonomyAsync();
    }

    /// <summary>Runs search with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <returns>The operation result.</returns>
    public static Task<SearchResult> SearchAsync(
            ReactiveMemoryService service,
            string query) =>
            SearchAsync(
            service,
            query,
            DefaultSearchLimit,
            null,
            null);

    /// <summary>Runs search with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <returns>The operation result.</returns>
    public static Task<SearchResult> SearchAsync(
            ReactiveMemoryService service,
            string query,
            int limit) =>
            SearchAsync(
            service,
            query,
            limit,
            null,
            null);

    /// <summary>Runs search with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public static Task<SearchResult> SearchAsync(
            ReactiveMemoryService service,
            string query,
            int limit,
            string? sector) =>
            SearchAsync(
            service,
            query,
            limit,
            sector,
            null);

    /// <summary>Documents the SearchAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "query">The query value.</param>
    /// <param name = "limit">The limit value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    public static Task<SearchResult> SearchAsync(
        ReactiveMemoryService service,
        string query,
        int limit,
        string? sector,
        string? vault)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.SearchAsync(query, limit, sector, vault);
    }

    /// <summary>Runs search relays with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <returns>The operation result.</returns>
    public static Task<SearchResult> SearchRelaysAsync(
            ReactiveMemoryService service,
            string query) =>
            SearchRelaysAsync(
            service,
            query,
            DefaultSearchLimit,
            null,
            null);

    /// <summary>Runs search relays with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <returns>The operation result.</returns>
    public static Task<SearchResult> SearchRelaysAsync(
            ReactiveMemoryService service,
            string query,
            int limit) =>
            SearchRelaysAsync(
            service,
            query,
            limit,
            null,
            null);

    /// <summary>Runs search relays with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public static Task<SearchResult> SearchRelaysAsync(
            ReactiveMemoryService service,
            string query,
            int limit,
            string? sector) =>
            SearchRelaysAsync(
            service,
            query,
            limit,
            sector,
            null);

    /// <summary>Documents the SearchRelaysAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "query">The query value.</param>
    /// <param name = "limit">The limit value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    public static Task<SearchResult> SearchRelaysAsync(
        ReactiveMemoryService service,
        string query,
        int limit,
        string? sector,
        string? vault)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.SearchRelaysAsync(query, limit, sector, vault);
    }

    /// <summary>Builds a context pack with the default response budget.</summary>
    /// <param name = "service">The memory service.</param>
    /// <param name = "query">The recall query.</param>
    /// <returns>The bounded context.</returns>
    public static Task<ContextPackResult> GetContextPackAsync(
        ReactiveMemoryService service,
        string query) =>
        GetContextPackAsync(
        service,
        query,
        new(),
        null,
        null,
        CancellationToken.None);

    /// <summary>Builds a context pack using explicit response bounds.</summary>
    /// <param name = "service">The memory service.</param>
    /// <param name = "query">The recall query.</param>
    /// <param name = "budget">The response bounds.</param>
    /// <param name = "sector">The optional project sector.</param>
    /// <param name = "vault">The optional vault.</param>
    /// <param name = "cancellationToken">Cancels the wait for recall.</param>
    /// <returns>The bounded context.</returns>
    public static Task<ContextPackResult> GetContextPackAsync(
        ReactiveMemoryService service,
        string query,
        ContextPackBudget budget,
        string? sector,
        string? vault,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(budget);
        return service.GetContextPackAsync(
            query,
            budget.MaxItems,
            budget.MaxCharacters,
            budget.SearchLimitPerSource,
            sector,
            vault,
            cancellationToken);
    }

    /// <summary>Runs check duplicate with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public static Task<DuplicateCheckResult> CheckDuplicateAsync(
            ReactiveMemoryService service,
            string content) =>
            CheckDuplicateAsync(
            service,
            content,
            DefaultDuplicateThreshold);

    /// <summary>Documents the CheckDuplicateAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "content">The content value.</param>
    /// <param name = "threshold">The threshold value.</param>
    public static Task<DuplicateCheckResult> CheckDuplicateAsync(
        ReactiveMemoryService service,
        string content,
        double threshold)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.CheckDuplicateAsync(content, threshold);
    }

    /// <summary>Runs migrate legacy storage with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <returns>The operation result.</returns>
    public static Task<StorageMigrationResult> MigrateLegacyStorageAsync(ReactiveMemoryService service) =>
            MigrateLegacyStorageAsync(
            service,
            false);

    /// <summary>Documents the MigrateLegacyStorageAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "apply">The apply value.</param>
    public static Task<StorageMigrationResult> MigrateLegacyStorageAsync(ReactiveMemoryService service, bool apply)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.MigrateLegacyStorageAsync(apply);
    }

    /// <summary>Runs add drawer with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AddDrawerResult> AddDrawerAsync(
            ReactiveMemoryService service,
            string sector,
            string vault,
            string content) =>
            AddDrawerAsync(
            service,
            sector,
            vault,
            content,
            null,
            null);

    /// <summary>Runs add drawer with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="sourceFile">The source file value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AddDrawerResult> AddDrawerAsync(
            ReactiveMemoryService service,
            string sector,
            string vault,
            string content,
            string? sourceFile) =>
            AddDrawerAsync(
            service,
            sector,
            vault,
            content,
            sourceFile,
            null);

    /// <summary>Documents the AddDrawerAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    /// <param name = "content">The content value.</param>
    /// <param name = "sourceFile">The sourceFile value.</param>
    /// <param name = "addedBy">The addedBy value.</param>
    public static Task<AddDrawerResult> AddDrawerAsync(
        ReactiveMemoryService service,
        string sector,
        string vault,
        string content,
        string? sourceFile,
        string? addedBy)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.AddDrawerAsync(sector, vault, content, sourceFile, addedBy);
    }

    /// <summary>Documents the DeleteDrawerAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "drawerId">The drawerId value.</param>
    public static Task<DeleteDrawerResult> DeleteDrawerAsync(ReactiveMemoryService service, string drawerId)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.DeleteDrawerAsync(drawerId);
    }

    /// <summary>Documents the GetDrawerAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "drawerId">The drawerId value.</param>
    public static Task<DrawerDetailsResult> GetDrawerAsync(ReactiveMemoryService service, string drawerId)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.GetDrawerAsync(drawerId);
    }

    /// <summary>Runs list drawers with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <returns>The operation result.</returns>
    public static Task<DrawerListResult> ListDrawersAsync(ReactiveMemoryService service) =>
            ListDrawersAsync(
            service,
            null,
            null,
            DefaultDrawerListLimit,
            0);

    /// <summary>Runs list drawers with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public static Task<DrawerListResult> ListDrawersAsync(
            ReactiveMemoryService service,
            string? sector) =>
            ListDrawersAsync(
            service,
            sector,
            null,
            DefaultDrawerListLimit,
            0);

    /// <summary>Runs list drawers with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public static Task<DrawerListResult> ListDrawersAsync(
            ReactiveMemoryService service,
            string? sector,
            string? vault) =>
            ListDrawersAsync(
            service,
            sector,
            vault,
            DefaultDrawerListLimit,
            0);

    /// <summary>Runs list drawers with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="limit">The limit value.</param>
    /// <returns>The operation result.</returns>
    public static Task<DrawerListResult> ListDrawersAsync(
            ReactiveMemoryService service,
            string? sector,
            string? vault,
            int limit) =>
            ListDrawersAsync(
            service,
            sector,
            vault,
            limit,
            0);

    /// <summary>Documents the ListDrawersAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    /// <param name = "limit">The limit value.</param>
    /// <param name = "offset">The offset value.</param>
    public static Task<DrawerListResult> ListDrawersAsync(
        ReactiveMemoryService service,
        string? sector,
        string? vault,
        int limit,
        int offset)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ListDrawersAsync(sector, vault, limit, offset);
    }

    /// <summary>Runs update drawer with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="drawerId">The drawer id value.</param>
    /// <returns>The operation result.</returns>
    public static Task<UpdateDrawerResult> UpdateDrawerAsync(
            ReactiveMemoryService service,
            string drawerId) =>
            UpdateDrawerAsync(
            service,
            drawerId,
            null,
            null,
            null);

    /// <summary>Runs update drawer with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="drawerId">The drawer id value.</param>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public static Task<UpdateDrawerResult> UpdateDrawerAsync(
            ReactiveMemoryService service,
            string drawerId,
            string? content) =>
            UpdateDrawerAsync(
            service,
            drawerId,
            content,
            null,
            null);

    /// <summary>Runs update drawer with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="drawerId">The drawer id value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public static Task<UpdateDrawerResult> UpdateDrawerAsync(
            ReactiveMemoryService service,
            string drawerId,
            string? content,
            string? sector) =>
            UpdateDrawerAsync(
            service,
            drawerId,
            content,
            sector,
            null);

    /// <summary>Documents the UpdateDrawerAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "drawerId">The drawerId value.</param>
    /// <param name = "content">The content value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    public static Task<UpdateDrawerResult> UpdateDrawerAsync(
        ReactiveMemoryService service,
        string drawerId,
        string? content,
        string? sector,
        string? vault)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.UpdateDrawerAsync(drawerId, content, sector, vault);
    }

    /// <summary>Runs hook settings with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <returns>The operation result.</returns>
    public static Task<HookSettingsResult> HookSettingsAsync(ReactiveMemoryService service) =>
            HookSettingsAsync(
            service,
            null,
            null);

    /// <summary>Runs hook settings with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="silentSave">The silent save value.</param>
    /// <returns>The operation result.</returns>
    public static Task<HookSettingsResult> HookSettingsAsync(
            ReactiveMemoryService service,
            bool? silentSave) =>
            HookSettingsAsync(
            service,
            silentSave,
            null);

    /// <summary>Documents the HookSettingsAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "silentSave">The silentSave value.</param>
    /// <param name = "desktopToast">The desktopToast value.</param>
    public static Task<HookSettingsResult> HookSettingsAsync(
        ReactiveMemoryService service,
        bool? silentSave,
        bool? desktopToast)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.HookSettingsAsync(silentSave, desktopToast);
    }

    /// <summary>Documents the MemoriesFiledAwayAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static Task<MemoriesFiledAwayResult> MemoriesFiledAwayAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.MemoriesFiledAwayAsync();
    }

    /// <summary>Documents the ReconnectAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    public static Task<ReconnectResult> ReconnectAsync(ReactiveMemoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ReconnectAsync();
    }

    /// <summary>Runs react to prompt with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="prompt">The prompt value.</param>
    /// <returns>The operation result.</returns>
    public static Task<PromptReactionResult> ReactToPromptAsync(
            ReactiveMemoryService service,
            string prompt) =>
            ReactToPromptAsync(
            service,
            prompt,
            null,
            null,
            null);

    /// <summary>Runs react to prompt with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="prompt">The prompt value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <returns>The operation result.</returns>
    public static Task<PromptReactionResult> ReactToPromptAsync(
            ReactiveMemoryService service,
            string prompt,
            string? agentName) =>
            ReactToPromptAsync(
            service,
            prompt,
            agentName,
            null,
            null);

    /// <summary>Runs react to prompt with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="prompt">The prompt value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public static Task<PromptReactionResult> ReactToPromptAsync(
            ReactiveMemoryService service,
            string prompt,
            string? agentName,
            string? sector) =>
            ReactToPromptAsync(
            service,
            prompt,
            agentName,
            sector,
            null);

    /// <summary>Documents the ReactToPromptAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "prompt">The prompt value.</param>
    /// <param name = "agentName">The agentName value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    public static Task<PromptReactionResult> ReactToPromptAsync(
        ReactiveMemoryService service,
        string prompt,
        string? agentName,
        string? sector,
        string? vault)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ReactToPromptAsync(prompt, agentName, sector, vault);
    }
}
