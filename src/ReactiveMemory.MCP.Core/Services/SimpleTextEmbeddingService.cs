// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Lightweight deterministic embedding generator for local vector-compatible search.</summary>
public static class SimpleTextEmbeddingService
{
    /// <summary>Number of decimal places retained in cosine-similarity results.</summary>
    private const int SimilarityDecimalPlaces = 3;

    /// <summary>Initial token buffer capacity.</summary>
    private const int TokenBufferCapacity = 32;

    /// <summary>Documents the Dimensions member.</summary>
    private const int Dimensions = 512;

    /// <summary>Documents the FnvOffsetBasis member.</summary>
    private const ulong FnvOffsetBasis = 14_695_981_039_346_656_037UL;

    /// <summary>Documents the FnvPrime member.</summary>
    private const ulong FnvPrime = 1_099_511_628_211UL;

    /// <summary>Gets the stable dimensionality for deterministic hash embeddings.</summary>
    public static int VectorDimensions => Dimensions;

    /// <summary>Generates a normalized embedding vector representing the specified text.</summary>
    /// <param name="text">
    /// The input text to embed. Cannot be null, empty, or consist only of white-space characters.
    /// </param>
    /// <returns>
    /// A read-only list of doubles containing the normalized embedding vector for the input text. The vector will
    /// contain all zeros if the input text contains no tokens.
    /// </returns>
    /// <remarks>
    /// The returned vector has a fixed dimensionality and is normalized to unit length. Identical input text will
    /// always produce the same embedding. This method is case-insensitive and ignores empty or white-space-only
    /// tokens.
    /// </remarks>
    public static IReadOnlyList<double> Embed(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        var vector = new double[Dimensions];
        var tokenCount = 0;
        foreach (var token in Tokenize(text))
        {
            var hash = StableHash(token);
            var index = (int)(hash % Dimensions);
            vector[index]++;
            tokenCount++;
        }

        var magnitude = tokenCount == 0 ? 0 : Math.Sqrt(vector.Sum(static v => v * v));
        if (magnitude > 0)
        {
            for (var i = 0; i < vector.Length; i++)
            {
                vector[i] /= magnitude;
            }
        }

        return vector;
    }

    /// <summary>Calculates the cosine similarity between two numeric vectors.</summary>
    /// <param name="left">The first vector to compare. Cannot be null.</param>
    /// <param name="right">The second vector to compare. Cannot be null.</param>
    /// <returns>
    /// A double value representing the cosine similarity between the two vectors, rounded to three decimal places.
    /// Returns 0 if either vector has zero magnitude.
    /// </returns>
    /// <remarks>
    /// Cosine similarity measures the cosine of the angle between two vectors, providing a value between -1 and 1.
    /// The calculation uses the minimum length of the two vectors; any extra elements in the longer vector are
    /// ignored.
    /// </remarks>
    public static double CosineSimilarity(IReadOnlyList<double> left, IReadOnlyList<double> right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        var length = Math.Min(left.Count, right.Count);
        var dot = 0.0;
        var leftMagnitude = 0.0;
        var rightMagnitude = 0.0;
        for (var i = 0; i < length; i++)
        {
            dot += left[i] * right[i];
            leftMagnitude += left[i] * left[i];
            rightMagnitude += right[i] * right[i];
        }

        return leftMagnitude ==
            0 ||
            rightMagnitude ==
            0 ? 0 : Math.Round(
            dot /
            (Math.Sqrt(leftMagnitude) *
            Math.Sqrt(rightMagnitude)),
            SimilarityDecimalPlaces);
    }

    /// <summary>Documents the Tokenize member.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The operation result.</returns>
    private static IEnumerable<string> Tokenize(string value)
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

    /// <summary>Documents the StableHash member.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The operation result.</returns>
    private static ulong StableHash(string value)
    {
        var hash = FnvOffsetBasis;
        foreach (var character in value)
        {
            hash ^= character;
            hash *= FnvPrime;
        }

        return hash;
    }
}
