// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Abstractions;
using ReactiveMemory.MCP.Core.Configuration;
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Services;
using ReactiveMemory.MCP.Core.Storage;

namespace ReactiveMemory.MCP.Tests;

/// <summary>Provides VectorStoreTests behavior.</summary>
public class VectorStoreTests
{
    /// <summary>Expected lexical score for the repeated-term fixture.</summary>
    private const double ExpectedLexicalScore = 0.233;

    /// <summary>Embedding calls required after retrying a transient error.</summary>
    private const int ExpectedEmbeddingAttempts = 2;

    /// <summary>Maximum wait for coordinated scoring operations.</summary>
    private const int ScoringTimeoutSeconds = 10;

    /// <summary>Shared fixture value for sector.</summary>
    private const string Sector = "sector";

    /// <summary>Shared fixture value for project.</summary>
    private const string Project = "project";

    /// <summary>Shared fixture value for reactive-memory-vector-cache.</summary>
    private const string ReactiveMemoryVectorCache = "reactive-memory-vector-cache";

    /// <summary>Shared fixture value for vectors.json.</summary>
    private const string VectorsJson = "vectors.json";

    /// <summary>Shared fixture value for legacy.</summary>
    private const string Legacy = "legacy";

    /// <summary>Fixture text containing repeated query terms.</summary>
    private const string AlphaAlphaBeta = "alpha alpha beta";

    /// <summary>Shared fixture value for PreviousProvider.</summary>
    private const string PreviousProvider = "PreviousProvider";

    /// <summary>Shared fixture value for delta.</summary>
    private const string Delta = "delta";

    /// <summary>Shared fixture value for alpha.</summary>
    private const string Alpha = "alpha";

    /// <summary>Maximum number of vector results requested by the filter fixture.</summary>
    private const int VectorQueryLimit = 5;

    /// <summary>Executes the Vector_Query_Returns_Filtered_Sector_And_Vault_Hits operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Vector_Query_Returns_Filtered_Sector_And_Vault_Hits()
    {
        const string Vault = "vault";

        var root = Path.Combine(Path.GetTempPath(), "reactive-memory-vector", Guid.NewGuid().ToString("N"));
        var options = new ReactiveMemoryOptions
        {
            CorePath = root,
            CollectionName = "reactivememory_entries",
            WalRootPath = Path.Combine(
            root,
            "wal")
        };
        using var store = new JsonVectorStore(options, new SimpleTextEmbeddingProvider());
        await store.InitializeAsync();
        await store.UpsertAsync(new(
            "1",
            "JWT authentication tokens for API",
            new Dictionary<string, string?> { [Sector] = Project, [Vault] = "backend" }));
        await store.UpsertAsync(new(
            "2",
            "Sprint planning milestones",
            new Dictionary<string, string?>
            {
            [Sector] = "notes",
            [Vault] = "planning"
            }));

        var result = await store.QueryAsync(
            "authentication tokens",
            VectorQueryLimit,
            new Dictionary<string, string?> { [Sector] = Project });

        await Assert.That(result.Hits.Count).IsEqualTo(1);
        await Assert.That(result.Hits[0].Metadata[Vault]).IsEqualTo("backend");
    }

    /// <summary>Repeated recall reuses incompatible document embeddings across unrelated writes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Query_Reuses_Legacy_Embedding_After_Unrelated_Upsert()
    {
        const string AlphaAlphaGamma = "alpha alpha gamma";

        var path = Path.Combine(
            Path.GetTempPath(),
            ReactiveMemoryVectorCache,
            Guid.NewGuid().ToString("N"),
            VectorsJson);
        var provider = new LexicalEmbeddingProvider();
        using var store = new JsonVectorStore(path, provider);
        await store.InitializeAsync();
        await store.UpsertAsync(new(
            Legacy,
            AlphaAlphaBeta,
            new Dictionary<string, string?>(),
            [1.0],
            PreviousProvider,
            1,
            1));

        var first = await store.QueryAsync(AlphaAlphaGamma, VectorQueryLimit);
        var second = await store.QueryAsync(AlphaAlphaGamma, VectorQueryLimit);
        await store.UpsertAsync(new("other", Delta, new Dictionary<string, string?>()));
        var afterWrite = await store.QueryAsync(AlphaAlphaGamma, VectorQueryLimit);

        await Assert.That(first.Hits[0].Similarity).IsEqualTo(ExpectedLexicalScore);
        await Assert.That(second.Hits[0].Similarity).IsEqualTo(first.Hits[0].Similarity);
        await Assert.That(afterWrite.Hits[0].Similarity).IsEqualTo(first.Hits[0].Similarity);
        await Assert.That(provider.DocumentCalls).IsEqualTo(1);
    }

    /// <summary>Transient document embedding failures remain retryable on the next recall.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Query_Retries_Transient_Document_Embedding_Failures()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            ReactiveMemoryVectorCache,
            Guid.NewGuid().ToString("N"),
            VectorsJson);
        var provider = new LexicalEmbeddingProvider(failFirstDocumentEmbedding: true);
        using var store = new JsonVectorStore(path, provider);
        await store.InitializeAsync();
        await store.UpsertAsync(new(
            Legacy,
            AlphaAlphaBeta,
            new Dictionary<string, string?>(),
            [1.0],
            PreviousProvider,
            1,
            1));

        Func<Task> query = () => store.QueryAsync(Alpha, VectorQueryLimit);
        await Assert.That(query).Throws<InvalidOperationException>();
        var retry = await store.QueryAsync(Alpha, VectorQueryLimit);

        await Assert.That(retry.Hits.Count).IsEqualTo(1);
        await Assert.That(provider.DocumentCalls).IsEqualTo(ExpectedEmbeddingAttempts);
    }

    /// <summary>Filtered recall avoids preparing incompatible documents in other projects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Query_Prepares_Only_Records_Matching_Filters()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            ReactiveMemoryVectorCache,
            Guid.NewGuid().ToString("N"),
            VectorsJson);
        var provider = new LexicalEmbeddingProvider();
        using var store = new JsonVectorStore(path, provider);
        await store.InitializeAsync();
        await store.UpsertAsync(new(
            Legacy,
            AlphaAlphaBeta,
            new Dictionary<string, string?> { [Sector] = "other-project" },
            [1.0],
            PreviousProvider,
            1,
            1));
        await store.UpsertAsync(new("selected", Alpha, new Dictionary<string, string?> { [Sector] = Project }));

        var result = await store.QueryAsync(
            Alpha,
            VectorQueryLimit,
            new Dictionary<string, string?> { [Sector] = Project });

        await Assert.That(result.Hits.Count).IsEqualTo(1);
        await Assert.That(result.Hits[0].Id).IsEqualTo("selected");
        await Assert.That(provider.DocumentCalls).IsEqualTo(0);
    }

    /// <summary>Prepared lexical data follows replacements, deletes, migrations and explicit reloads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Query_Refreshes_Prepared_Data_After_Storage_Changes()
    {
        const string Gamma = "gamma";

        var path = Path.Combine(
            Path.GetTempPath(),
            ReactiveMemoryVectorCache,
            Guid.NewGuid().ToString("N"),
            VectorsJson);
        using var store = new JsonVectorStore(path, new LexicalEmbeddingProvider());
        await store.InitializeAsync();
        await store.UpsertAsync(new("1", Alpha, new Dictionary<string, string?>()));
        await Assert.That((await store.QueryAsync(Alpha, VectorQueryLimit)).Hits.Count).IsEqualTo(1);

        await store.UpsertAsync(new("1", "beta", new Dictionary<string, string?>()));
        await Assert.That((await store.QueryAsync(Alpha, VectorQueryLimit)).Hits.Count).IsEqualTo(0);
        await Assert.That((await store.QueryAsync("beta", VectorQueryLimit)).Hits.Count).IsEqualTo(1);

        await store.MigrateAsync([new VectorRecord("1", Gamma, new Dictionary<string, string?>())], apply: true);
        await Assert.That((await store.QueryAsync("beta", VectorQueryLimit)).Hits.Count).IsEqualTo(0);
        await Assert.That((await store.QueryAsync(Gamma, VectorQueryLimit)).Hits.Count).IsEqualTo(1);

        await store.DeleteAsync("1");
        await Assert.That((await store.QueryAsync(Gamma, VectorQueryLimit)).Hits.Count).IsEqualTo(0);

        using (var writer = new JsonVectorStore(path, new LexicalEmbeddingProvider()))
        {
            await writer.InitializeAsync();
            await writer.UpsertAsync(new("1", Delta, new Dictionary<string, string?>()));
        }

        await store.InitializeAsync();
        await Assert.That((await store.QueryAsync(Gamma, VectorQueryLimit)).Hits.Count).IsEqualTo(0);
        await Assert.That((await store.QueryAsync(Delta, VectorQueryLimit)).Hits.Count).IsEqualTo(1);
    }

    /// <summary>A scoring reader observes its snapshot while a writer publishes a replacement.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Query_Scoring_Allows_Concurrent_Writes_Without_Changing_Its_Snapshot()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "reactive-memory-vector-concurrent",
            Guid.NewGuid().ToString("N"),
            VectorsJson);
        using var provider = new BlockingEmbeddingProvider();
        using var store = new JsonVectorStore(path, provider);
        await store.InitializeAsync();
        await store.UpsertAsync(new("1", Alpha, new Dictionary<string, string?>()));
        var query = Task.Run(() => store.QueryAsync(Alpha, VectorQueryLimit));
        try
        {
            await provider.ScoringStarted.Task.WaitAsync(TimeSpan.FromSeconds(ScoringTimeoutSeconds));
            await store.UpsertAsync(new(
                "1",
                "beta",
                new Dictionary<string, string?>())).WaitAsync(TimeSpan.FromSeconds(ScoringTimeoutSeconds));
        }
        finally
        {
            provider.ReleaseScoring.Set();
        }

        var original = await query;
        var replacement = await store.QueryAsync("beta", VectorQueryLimit);
        await Assert.That(original.Hits[0].Content).IsEqualTo(Alpha);
        await Assert.That(replacement.Hits[0].Content).IsEqualTo("beta");
    }

    /// <summary>Isolates lexical scoring while counting document embedding recomputation.</summary>
    /// <param name="failFirstDocumentEmbedding">Whether to fail the first legacy-document preparation.</param>
    private sealed class LexicalEmbeddingProvider(bool failFirstDocumentEmbedding = false) : IEmbeddingProvider
    {
        /// <inheritdoc/>
        public string ProviderId => "Lexical";

        /// <inheritdoc/>
        public int Version => 1;

        /// <inheritdoc/>
        public int Dimensions => 1;

        /// <summary>Gets how often the legacy document was embedded.</summary>
        public int DocumentCalls { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<double> Embed(string text)
        {
            if (string.Equals(text, AlphaAlphaBeta, StringComparison.Ordinal))
            {
                DocumentCalls++;
                if (failFirstDocumentEmbedding && DocumentCalls == 1)
                {
                    throw new InvalidOperationException("The embedding provider failed transiently.");
                }
            }

            return [1.0];
        }

        /// <inheritdoc/>
        public double Similarity(IReadOnlyList<double> left, IReadOnlyList<double> right) => 0;
    }

    /// <summary>Coordinates one synchronous scoring call with an asynchronous test writer.</summary>
    private sealed class BlockingEmbeddingProvider : IEmbeddingProvider, IDisposable
    {
        /// <summary>Maximum wait for the blocking embedding fixture.</summary>
        private const int BlockingTimeoutSeconds = 20;

        /// <inheritdoc/>
        public string ProviderId => "Blocking";

        /// <inheritdoc/>
        public int Version => 1;

        /// <inheritdoc/>
        public int Dimensions => 1;

        /// <summary>Gets the notification that a query reached scoring.</summary>
        public TaskCompletionSource ScoringStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the signal permitting the synchronous scoring method to continue.</summary>
        public ManualResetEventSlim ReleaseScoring { get; } = new();

        /// <inheritdoc/>
        public IReadOnlyList<double> Embed(string text) => [1.0];

        /// <inheritdoc/>
        public double Similarity(IReadOnlyList<double> left, IReadOnlyList<double> right)
        {
            _ = ScoringStarted.TrySetResult();
            if (!ReleaseScoring.Wait(TimeSpan.FromSeconds(BlockingTimeoutSeconds)))
            {
                throw new TimeoutException("The test did not release scoring.");
            }

            return 0;
        }

        /// <inheritdoc/>
        public void Dispose() => ReleaseScoring.Dispose();
    }
}
