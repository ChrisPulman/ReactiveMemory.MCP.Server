// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Abstractions;
using ReactiveMemory.MCP.Core.Configuration;
using ReactiveMemory.MCP.Core.Constants;
using ReactiveMemory.MCP.Core.Entities;
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Storage;

namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Main application service implementing ReactiveMemory operations.</summary>
[System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
public sealed partial class ReactiveMemoryService : IDisposable
{
    /// <summary>Default number of context items returned to an agent.</summary>
    private const int DefaultContextItemLimit = 8;

    /// <summary>Default character budget for a compact context response.</summary>
    private const int DefaultContextCharacterLimit = 6000;

    /// <summary>Default candidate count per context search source.</summary>
    private const int DefaultContextSearchLimit = 12;

    /// <summary>Default number of relevant managed memories returned.</summary>
    private const int DefaultRelevantMemoryLimit = 5;

    /// <summary>Shared memory metadata value for vault.</summary>
    private const string VaultKey = "vault";

    /// <summary>Shared memory metadata value for Reason.</summary>
    private const string ReasonKey = "Reason";

    /// <summary>Shared memory metadata value for delete.</summary>
    private const string DeleteAction = "delete";

    /// <summary>Shared memory metadata value for drawerId.</summary>
    private const string DrawerIdKey = "drawerId";

    /// <summary>Shared memory metadata value for sector.</summary>
    private const string SectorKey = "sector";

    /// <summary>Shared memory metadata value for topic.</summary>
    private const string TopicKey = "topic";

    /// <summary>Shared memory metadata value for agent.</summary>
    private const string AgentKey = "agent";

    /// <summary>Number of optional search filters included in result metadata.</summary>
    private const int SearchFilterCapacity = 2;

    /// <summary>Default similarity required for duplicate detection.</summary>
    private const double DefaultDuplicateThreshold = 0.9;

    /// <summary>Maximum text length included in duplicate-match previews.</summary>
    private const int DuplicatePreviewLength = 80;

    /// <summary>Maximum candidate count requested from the vector store during duplicate detection.</summary>
    private const int DuplicateVectorQueryLimit = 50;

    /// <summary>Minimum lexical score required to confirm a vector duplicate.</summary>
    private const double MinimumDuplicateLexicalScore = 0.55;

    /// <summary>Maximum lexical score required to confirm a vector duplicate.</summary>
    private const double MaximumDuplicateLexicalScore = 0.85;

    /// <summary>Confidence assigned to sensitive content that must not be stored.</summary>
    private const double SensitiveClassificationConfidence = 0.99;

    /// <summary>Confidence assigned to personal preferences.</summary>
    private const double PersonalPreferenceClassificationConfidence = 0.9;

    /// <summary>Confidence assigned to short-term context.</summary>
    private const double ShortTermClassificationConfidence = 0.82;

    /// <summary>Confidence assigned to irrelevant content.</summary>
    private const double IrrelevantClassificationConfidence = 0.85;

    /// <summary>Confidence assigned to durable information.</summary>
    private const double DurableClassificationConfidence = 0.78;

    /// <summary>Maximum drawer text length included in a relay identity.</summary>
    private const int RelayIdentityPreviewLength = 160;

    /// <summary>Similarity assigned when a candidate contains the complete query.</summary>
    private const double ContainedQuerySimilarity = 0.99;

    /// <summary>Number of decimal places retained in lexical similarity scores.</summary>
    private const int SimilarityDecimalPlaces = 3;

    /// <summary>Initial token buffer capacity.</summary>
    private const int TokenBufferCapacity = 32;

    /// <summary>Maximum number of inferred topics retained for a drawer.</summary>
    private const int MaximumInferredTopics = 8;

    /// <summary>Default duplicate threshold used by memory pruning.</summary>
    private const double DefaultPruneDuplicateThreshold = 0.92;

    /// <summary>Confidence assigned to irrelevant-memory deletion recommendations.</summary>
    private const double IrrelevantPruneConfidence = 0.95;

    /// <summary>Confidence assigned to stale-context deletion recommendations.</summary>
    private const double StaleContextPruneConfidence = 0.9;

    /// <summary>Confidence assigned to contradiction review recommendations.</summary>
    private const double ContradictionPruneConfidence = 0.86;

    /// <summary>Maximum content length used by drawer identifiers from earlier releases.</summary>
    private const int LegacyDrawerIdContentLength = 100;

    /// <summary>Number of hexadecimal hash characters retained in stable identifiers.</summary>
    private const int StableIdHashLength = 24;

    /// <summary>Maximum number of drawers returned by a paged list request.</summary>
    private const int MaximumDrawerListLimit = 200;

    /// <summary>Documents the _drawerStore member.</summary>
    private readonly DrawerStore _drawerStore;

    /// <summary>Documents the _vectorStore member.</summary>
    private readonly IVectorStore _vectorStore;

    /// <summary>Documents the _relayVectorStore member.</summary>
    private readonly IVectorStore _relayVectorStore;

    /// <summary>Documents the _knowledgeGraphStore member.</summary>
    private readonly KnowledgeGraphStore _knowledgeGraphStore;

    /// <summary>Documents the _writeAheadLog member.</summary>
    private readonly WriteAheadLog _writeAheadLog;

    /// <summary>Documents the _explicitTunnelStore member.</summary>
    private readonly ExplicitTunnelStore _explicitTunnelStore;

    /// <summary>Documents the _hookStateStore member.</summary>
    private readonly HookStateStore _hookStateStore;

    /// <summary>Documents the _entityRegistry member.</summary>
    private readonly EntityRegistry _entityRegistry;

    /// <summary>Documents the _localModelRuntime member.</summary>
    private readonly ILocalModelRuntime _localModelRuntime;

    /// <summary>Documents the _contextPackService member.</summary>
    private readonly ContextPackService _contextPackService;

    /// <summary>Orders changes that update the drawer and both of its search indexes.</summary>
    private readonly SemaphoreSlim _drawerMutationGate = new(1, 1);

    /// <summary>Documents the _nextAutomaticPruneUtc member.</summary>
    private DateTimeOffset _nextAutomaticPruneUtc;

    /// <summary>Documents the _automaticPruneRunning member.</summary>
    private int _automaticPruneRunning;

    /// <summary>Initializes a new instance of the <see cref="ReactiveMemoryService"/> class.</summary>
    /// <param name="options">The memory configuration.</param>
    /// <param name="stores">The persistent stores used by this service.</param>
    /// <param name="localModelRuntime">The optional local model runtime.</param>
    public ReactiveMemoryService(
        ReactiveMemoryOptions options,
        MemoryStores stores,
        ILocalModelRuntime localModelRuntime)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(stores);
        ArgumentNullException.ThrowIfNull(localModelRuntime);
        ArgumentNullException.ThrowIfNull(stores.DrawerStore);
        ArgumentNullException.ThrowIfNull(stores.VectorStore);
        ArgumentNullException.ThrowIfNull(stores.RelayVectorStore);
        ArgumentNullException.ThrowIfNull(stores.KnowledgeGraphStore);
        ArgumentNullException.ThrowIfNull(stores.WriteAheadLog);
        ArgumentNullException.ThrowIfNull(stores.ExplicitTunnelStore);
        ArgumentNullException.ThrowIfNull(stores.HookStateStore);
        ArgumentNullException.ThrowIfNull(stores.EntityRegistry);
        Options = options;
        _drawerStore = stores.DrawerStore;
        _vectorStore = stores.VectorStore;
        _relayVectorStore = stores.RelayVectorStore;
        _knowledgeGraphStore = stores.KnowledgeGraphStore;
        _writeAheadLog = stores.WriteAheadLog;
        _explicitTunnelStore = stores.ExplicitTunnelStore;
        _hookStateStore = stores.HookStateStore;
        _entityRegistry = stores.EntityRegistry;
        _localModelRuntime = localModelRuntime;
        _contextPackService = new(SearchRelaysAsync, SearchAsync);
    }

    /// <summary>Gets effective ReactiveMemory options.</summary>
    public ReactiveMemoryOptions Options { get; }

    /// <summary>Gets the debugger display text.</summary>
    [System.Diagnostics.DebuggerBrowsable(System.Diagnostics.DebuggerBrowsableState.Never)]
    private string DebuggerDisplay
    {
        get
        {
            return GetType().Name;
        }
    }

    /// <summary>Runs create with the default options.</summary>
    /// <param name="options">The options value.</param>
    /// <returns>The operation result.</returns>
    public static Task<ReactiveMemoryService> CreateAsync(ReactiveMemoryOptions options) =>
        CreateAsync(
        options,
        null,
        null,
        null);

    /// <summary>Runs create with the default options.</summary>
    /// <param name="options">The options value.</param>
    /// <param name="vectorStore">The vector store value.</param>
    /// <returns>The operation result.</returns>
    public static Task<ReactiveMemoryService> CreateAsync(
        ReactiveMemoryOptions options,
        IVectorStore? vectorStore) =>
        CreateAsync(
        options,
        vectorStore,
        null,
        null);

    /// <summary>Runs create with the default options.</summary>
    /// <param name="options">The options value.</param>
    /// <param name="vectorStore">The vector store value.</param>
    /// <param name="relayVectorStore">The relay vector store value.</param>
    /// <returns>The operation result.</returns>
    public static Task<ReactiveMemoryService> CreateAsync(
        ReactiveMemoryOptions options,
        IVectorStore? vectorStore,
        IVectorStore? relayVectorStore) =>
        CreateAsync(
        options,
        vectorStore,
        relayVectorStore,
        null);

    /// <summary>Creates a fully initialized service instance.</summary>
    /// <param name="options">The options value.</param>
    /// <param name="vectorStore">The vectorStore value.</param>
    /// <param name="relayVectorStore">The relayVectorStore value.</param>
    /// <param name="localModelRuntime">The localModelRuntime value.</param>
    /// <returns>The operation result.</returns>
    public static async Task<ReactiveMemoryService> CreateAsync(
        ReactiveMemoryOptions options,
        IVectorStore? vectorStore,
        IVectorStore? relayVectorStore,
        ILocalModelRuntime? localModelRuntime)
    {
        ArgumentNullException.ThrowIfNull(options);
        var drawerStore = new DrawerStore(options);
        var resolvedLocalModelRuntime =
            localModelRuntime ??
            new LocalModelRuntimeStatusProvider(
            options,
            new ReflectionOnnxExecutionProviderProbe());
        var embeddingProvider = LocalModelEmbeddingProviderFactory.Create(options, resolvedLocalModelRuntime);
        var resolvedVectorStore =
            vectorStore ??
            new JsonVectorStore(
            options,
            embeddingProvider,
            options.CollectionName);
        var resolvedRelayVectorStore =
            relayVectorStore ??
            new JsonVectorStore(
            options,
            embeddingProvider,
            options.RelayCollectionName);
        var knowledgeGraphStore = new KnowledgeGraphStore(options.KnowledgeGraphPath);
        var writeAheadLog = new WriteAheadLog(options.WalRootPath);
        var explicitTunnelStore = new ExplicitTunnelStore(options);
        var hookStateStore = new HookStateStore(options);
        var entityRegistry = new EntityRegistry(options.EntityRegistryPath);
        await drawerStore.InitializeAsync();
        await resolvedVectorStore.InitializeAsync();
        await resolvedRelayVectorStore.InitializeAsync();
        await knowledgeGraphStore.InitializeAsync();
        await explicitTunnelStore.InitializeAsync();
        await hookStateStore.InitializeAsync();
        await entityRegistry.InitializeAsync();
        return new(
            options,
            new MemoryStores
            {
                DrawerStore = drawerStore,
                VectorStore = resolvedVectorStore,
                RelayVectorStore = resolvedRelayVectorStore,
                KnowledgeGraphStore = knowledgeGraphStore,
                WriteAheadLog = writeAheadLog,
                ExplicitTunnelStore = explicitTunnelStore,
                HookStateStore = hookStateStore,
                EntityRegistry = entityRegistry,
            },
            resolvedLocalModelRuntime);
    }

    /// <inheritdoc/>
    public void Dispose() => _drawerMutationGate.Dispose();

    /// <summary>Returns high-level status of the current core.</summary>
    /// <returns>The operation result.</returns>
    public async Task<StatusResult> StatusAsync()
    {
        var entries = await _drawerStore.GetAllAsync();
        var sectors = entries.GroupBy(static item => item.Sector, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Count(), StringComparer.Ordinal);
        var vaults = entries.GroupBy(static item => item.Vault, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Count(), StringComparer.Ordinal);
        return new(
            entries.Count,
            sectors,
            vaults,
            Options.CorePath,
            ProtocolConstants.CoreProtocol,
            ProtocolConstants.AaakSpec,
            _localModelRuntime.GetStatus());
    }

    /// <summary>Returns fallback-safe local model/NPU runtime status.</summary>
    /// <returns>The operation result.</returns>
    public LocalModelStatusResult LocalModelStatus() => _localModelRuntime.GetStatus();

    /// <summary>Lists sectors with drawer counts.</summary>
    /// <returns>The operation result.</returns>
    public async Task<SectorsResult> ListSectorsAsync()
    {
        var status = await StatusAsync();
        return new(status.Sectors);
    }

    /// <summary>Lists vaults, optionally within a sector.</summary>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public async Task<VaultsResult> ListVaultsAsync(string? sector)
    {
        var entries = await _drawerStore.GetAllAsync();
        var filtered = sector is null
            ? entries
            : entries.Where(entry => string.Equals(entry.Sector, sector, StringComparison.Ordinal)).ToList();
        var vaults = filtered.GroupBy(static item => item.Vault, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Count(), StringComparer.Ordinal);
        return new(sector, vaults);
    }

    /// <summary>Returns the full sector-vault taxonomy.</summary>
    /// <returns>The operation result.</returns>
    public async Task<TaxonomyResult> GetTaxonomyAsync()
    {
        var entries = await _drawerStore.GetAllAsync();
        var taxonomy =
            entries.GroupBy(static item => item.Sector, StringComparer.Ordinal)
            .ToDictionary(
                static group => group.Key,
                static group => (IReadOnlyDictionary<string, int>)group.GroupBy(
                    static item => item.Vault,
                    StringComparer.Ordinal)
                    .ToDictionary(
                        static vault => vault.Key,
                        static vault => vault.Count(),
                        StringComparer.Ordinal),
                StringComparer.Ordinal);
        return new(taxonomy);
    }

    /// <summary>Executes semantic drawer search.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public async Task<SearchResult> SearchAsync(string query, int limit, string? sector, string? vault)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        var filters = new Dictionary<string, string?>(SearchFilterCapacity)
        {
            [SectorKey] = sector,
            [VaultKey] = vault,
        };
        var vectorResults = await _vectorStore.QueryAsync(query, limit, filters);
        var hits = vectorResults.Hits
            .Select(static hit => new SearchHit(
                hit.Id,
                hit.Content,
                GetMetadataValue(hit.Metadata, SectorKey),
                GetMetadataValue(hit.Metadata, VaultKey),
                Path.GetFileName(GetMetadataValue(hit.Metadata, "source_file", "?")),
                hit.Similarity))
            .ToList();
        return new(query, filters, hits);
    }

    /// <summary>Executes compact relay/closet search.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public async Task<SearchResult> SearchRelaysAsync(string query, int limit, string? sector, string? vault)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        var filters = new Dictionary<string, string?>(SearchFilterCapacity)
        {
            [SectorKey] = sector,
            [VaultKey] = vault,
        };
        var vectorResults = await _relayVectorStore.QueryAsync(query, limit, filters);
        var hits = vectorResults.Hits
            .Select(static hit => new SearchHit(
                hit.Id,
                hit.Content,
                GetMetadataValue(hit.Metadata, SectorKey),
                GetMetadataValue(hit.Metadata, VaultKey),
                Path.GetFileName(GetMetadataValue(hit.Metadata, "source_file", "?")),
                hit.Similarity))
            .ToList();
        return new(query, filters, hits);
    }

    /// <summary>Runs get context pack with the default options.</summary>
    /// <param name="query">The query value.</param>
    /// <returns>The operation result.</returns>
    public Task<ContextPackResult> GetContextPackAsync(string query) =>
        GetContextPackAsync(
        query,
        DefaultContextItemLimit,
        DefaultContextCharacterLimit,
        DefaultContextSearchLimit,
        null,
        null,
        default);

    /// <summary>Runs get context pack with the default options.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="maxItems">The max items value.</param>
    /// <returns>The operation result.</returns>
    public Task<ContextPackResult> GetContextPackAsync(
        string query,
        int maxItems) =>
        GetContextPackAsync(
        query,
        maxItems,
        DefaultContextCharacterLimit,
        DefaultContextSearchLimit,
        null,
        null,
        default);

    /// <summary>Runs get context pack with the default options.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="maxItems">The max items value.</param>
    /// <param name="maxCharacters">The max characters value.</param>
    /// <returns>The operation result.</returns>
    public Task<ContextPackResult> GetContextPackAsync(
        string query,
        int maxItems,
        int maxCharacters) =>
        GetContextPackAsync(
        query,
        maxItems,
        maxCharacters,
        DefaultContextSearchLimit,
        null,
        null,
        default);

    /// <summary>Runs get context pack with the default options.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="maxItems">The max items value.</param>
    /// <param name="maxCharacters">The max characters value.</param>
    /// <param name="searchLimitPerSource">The search limit per source value.</param>
    /// <returns>The operation result.</returns>
    public Task<ContextPackResult> GetContextPackAsync(
        string query,
        int maxItems,
        int maxCharacters,
        int searchLimitPerSource) =>
        GetContextPackAsync(
        query,
        maxItems,
        maxCharacters,
        searchLimitPerSource,
        null,
        null,
        default);

    /// <summary>Runs get context pack with the default options.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="maxItems">The max items value.</param>
    /// <param name="maxCharacters">The max characters value.</param>
    /// <param name="searchLimitPerSource">The search limit per source value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public Task<ContextPackResult> GetContextPackAsync(
        string query,
        int maxItems,
        int maxCharacters,
        int searchLimitPerSource,
        string? sector) =>
        GetContextPackAsync(
        query,
        maxItems,
        maxCharacters,
        searchLimitPerSource,
        sector,
        null,
        default);

    /// <summary>Runs get context pack with the default options.</summary>
    /// <param name="query">The query value.</param>
    /// <param name="maxItems">The max items value.</param>
    /// <param name="maxCharacters">The max characters value.</param>
    /// <param name="searchLimitPerSource">The search limit per source value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public Task<ContextPackResult> GetContextPackAsync(
        string query,
        int maxItems,
        int maxCharacters,
        int searchLimitPerSource,
        string? sector,
        string? vault) =>
        GetContextPackAsync(
        query,
        maxItems,
        maxCharacters,
        searchLimitPerSource,
        sector,
        vault,
        default);

    /// <summary>
    /// Retrieves a compact, sector-diverse context pack by searching relay hints and full memories concurrently.
    /// </summary>
    /// <param name="query">The query value.</param>
    /// <param name="maxItems">The maxItems value.</param>
    /// <param name="maxCharacters">The maxCharacters value.</param>
    /// <param name="searchLimitPerSource">The searchLimitPerSource value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="cancellationToken">The cancellationToken value.</param>
    /// <returns>The operation result.</returns>
    public Task<ContextPackResult> GetContextPackAsync(
        string query,
        int maxItems,
        int maxCharacters,
        int searchLimitPerSource,
        string? sector,
        string? vault,
        CancellationToken cancellationToken) => _contextPackService.CreateAsync(
            query,
            new(maxItems, maxCharacters, searchLimitPerSource),
            sector,
            vault,
            cancellationToken);
}
