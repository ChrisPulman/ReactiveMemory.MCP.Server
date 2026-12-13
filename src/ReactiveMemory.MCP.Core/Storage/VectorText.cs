// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ReactiveMemory.MCP.Core.Storage;

/// <summary>Provides lexical scoring operations used by vector search.</summary>
internal static class VectorText
{
    /// <summary>Number of decimal places retained in lexical overlap scores.</summary>
    private const int SimilarityDecimalPlaces = 3;

    /// <summary>Initial token buffer capacity.</summary>
    private const int TokenBufferCapacity = 32;

    /// <summary>Calculates query-token overlap with content.</summary>
    /// <param name = "queryText">The query text.</param>
    /// <param name = "content">The candidate content.</param>
    /// <returns>The normalized token-overlap score.</returns>
    internal static double TokenOverlap(
        string queryText,
        string content) =>
        TokenOverlap(
        Tokenize(queryText).ToArray(),
        Tokenize(content).ToHashSet(StringComparer.Ordinal));

    /// <summary>Calculates overlap using already prepared tokens.</summary>
    /// <param name = "queryTokens">Query tokens, including repetitions.</param>
    /// <param name = "contentTokens">Unique content tokens.</param>
    /// <returns>The normalized token-overlap score.</returns>
    internal static double TokenOverlap(IReadOnlyList<string> queryTokens, IReadOnlySet<string> contentTokens)
    {
        if (queryTokens.Count == 0 || contentTokens.Count == 0)
        {
            return 0;
        }

        var matched = 0;
        for (var index = 0; index < queryTokens.Count; index++)
        {
            if (contentTokens.Contains(queryTokens[index]))
            {
                matched++;
            }
        }

        return Math.Round((double)matched / queryTokens.Count, SimilarityDecimalPlaces);
    }

    /// <summary>Tokenizes text for lexical matching.</summary>
    /// <param name = "value">The text to tokenize.</param>
    /// <returns>The normalized tokens.</returns>
    internal static IEnumerable<string> Tokenize(string value)
    {
        var buffer = new List<char>(TokenBufferCapacity);
        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character) || character == '_')
            {
                buffer.Add(char.ToLowerInvariant(character));
                continue;
            }

            if (buffer.Count > 0)
            {
                yield return new string(buffer.ToArray());
                buffer.Clear();
            }
        }

        if (buffer.Count == 0)
        {
            yield break;
        }

        yield return new string(buffer.ToArray());
    }
}
