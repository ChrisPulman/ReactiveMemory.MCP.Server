// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using ReactiveMemory.MCP.Core.Models;

namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Implements memory text operations.</summary>
public sealed partial class ReactiveMemoryService
{
    /// <summary>Documents the BuildRelayContent member.</summary>
    /// <param name="entry">The entry value.</param>
    /// <returns>The operation result.</returns>
    private static string BuildRelayContent(DrawerRecord entry)
    {
        var topic = string.IsNullOrWhiteSpace(entry.Topic) ? entry.Vault : entry.Topic;
        var preview = entry.Text.Length <= RelayIdentityPreviewLength
            ? entry.Text
            : entry.Text[..RelayIdentityPreviewLength];
        return $"{topic}|{entry.Sector}|{entry.Vault}|{entry.Relay ?? "relay_default"}|{preview}";
    }

    /// <summary>Runs get metadata value with the default options.</summary>
    /// <param name="metadata">The metadata value.</param>
    /// <param name="key">The key value.</param>
    /// <returns>The operation result.</returns>
    private static string GetMetadataValue(
        IReadOnlyDictionary<string, string?> metadata,
        string key)
        => GetMetadataValue(metadata, key, "unknown");

    /// <summary>Documents the GetMetadataValue member.</summary>
    /// <param name="metadata">The metadata value.</param>
    /// <param name="key">The key value.</param>
    /// <param name="fallback">The fallback value.</param>
    /// <returns>The operation result.</returns>
    private static string GetMetadataValue(
        IReadOnlyDictionary<string, string?> metadata,
        string key,
        string fallback)
        => metadata.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value) ? value : fallback;

    /// <summary>Documents the SanitizeName member.</summary>
    /// <param name="value">The supplied value.</param>
    /// <param name="fieldName">The fieldName value.</param>
    /// <returns>The operation result.</returns>
    private static string SanitizeName(string value, string fieldName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var trimmed = value.Trim();
        if (trimmed.Contains("..", StringComparison.Ordinal) || trimmed.Contains('/') || trimmed.Contains('\\'))
        {
            throw new ArgumentException($"{fieldName} contains invalid path characters.", fieldName);
        }

        if (trimmed.Contains('\0'))
        {
            throw new ArgumentException($"{fieldName} contains null bytes.", fieldName);
        }

        return trimmed;
    }

    /// <summary>Documents the SanitizeSimpleToken member.</summary>
    /// <param name="value">The supplied value.</param>
    /// <param name="fieldName">The fieldName value.</param>
    /// <returns>The operation result.</returns>
    private static string SanitizeSimpleToken(string value, string fieldName)
        => SanitizeName(value, fieldName).Replace(' ', '_');

    /// <summary>Documents the SanitizeContent member.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The operation result.</returns>
    private static string SanitizeContent(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        if (value.Contains('\0'))
        {
            throw new ArgumentException("content contains null bytes.", nameof(value));
        }

        return value.Trim();
    }

    /// <summary>Documents the NormalizeForDuplicate member.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The operation result.</returns>
    private static string NormalizeForDuplicate(string value)
        => string.Join(' ', TokenizeForComparison(value));

    /// <summary>Documents the DuplicateLexicalScore member.</summary>
    /// <param name="normalizedContent">The normalizedContent value.</param>
    /// <param name="normalizedCandidate">The normalizedCandidate value.</param>
    /// <returns>The operation result.</returns>
    private static double DuplicateLexicalScore(string normalizedContent, string normalizedCandidate)
    {
        if (string.Equals(normalizedContent, normalizedCandidate, StringComparison.Ordinal))
        {
            return 1.0;
        }

        if (normalizedContent.Length > 0 &&
            normalizedCandidate.Length > 0 &&
            (normalizedCandidate.Contains(normalizedContent, StringComparison.Ordinal) ||
                normalizedContent.Contains(normalizedCandidate, StringComparison.Ordinal)))
        {
            return ContainedQuerySimilarity;
        }

        var contentTerms = normalizedContent.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var candidateTerms = normalizedCandidate.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.Ordinal);
        if (contentTerms.Length == 0 || candidateTerms.Count == 0)
        {
            return 0;
        }

        var matched = contentTerms.Count(candidateTerms.Contains);
        return Math.Round((double)matched / contentTerms.Length, SimilarityDecimalPlaces);
    }

    /// <summary>Documents the TokenizeForComparison member.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The operation result.</returns>
    private static IEnumerable<string> TokenizeForComparison(string value)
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

    /// <summary>Documents the ClassifyCategory member.</summary>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    private static MemoryClassificationCategory ClassifyCategory(string content)
    {
        var lower = content.ToLowerInvariant();
        if (ContainsAny(
            lower,
            "password",
            "api key",
            "apikey",
            "secret",
            "ssn",
            "social security",
            "credit card",
            "private key",
            "bearer ",
            "sk-"))
        {
            return MemoryClassificationCategory.SensitiveDoNotStore;
        }

        if (ContainsAny(
            lower,
            "i prefer",
            "user prefers",
            "my preference",
            "please always",
            "i like",
            "i dislike",
            "prefer ",
            "preference"))
        {
            return MemoryClassificationCategory.PersonalPreference;
        }

        if (ContainsAny(
            lower,
            "for this session",
            "this session",
            "temporary",
            "current branch",
            "today",
            "for now",
            "this conversation"))
        {
            return MemoryClassificationCategory.ShortTermContext;
        }

        return IsIrrelevant(lower)
            ? MemoryClassificationCategory.Irrelevant
            : MemoryClassificationCategory.LongTermFact;
    }

    /// <summary>Documents the IsIrrelevant member.</summary>
    /// <param name="lower">The lower value.</param>
    /// <returns>The operation result.</returns>
    private static bool IsIrrelevant(string lower)
    {
        var compact = lower.Trim().Trim('.', '!', '?');
        return (compact.Length <= 12 &&
                ContainsAny(compact, "ok", "okay", "thanks", "thank you", "yes", "no", "cool", "great")) ||
            (compact.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 2 &&
                ContainsAny(compact, "ok", "thanks", "hello", "hi"));
    }

    /// <summary>Documents the ContainsAny member.</summary>
    /// <param name="value">The supplied value.</param>
    /// <param name="needles">The needles value.</param>
    /// <returns>The operation result.</returns>
    private static bool ContainsAny(string value, params string[] needles)
        => System.Array.Exists(needles, needle => value.Contains(needle, StringComparison.Ordinal));

    /// <summary>Documents the GetStorageLocation member.</summary>
    /// <param name="category">The category value.</param>
    /// <returns>The operation result.</returns>
    private static (string Sector, string Vault) GetStorageLocation(MemoryClassificationCategory category)
        => category switch
        {
            MemoryClassificationCategory.PersonalPreference => ("sector_user", "preferences"),
            MemoryClassificationCategory.LongTermFact => ("sector_knowledge", "long-term-facts"),
            MemoryClassificationCategory.ShortTermContext => ("sector_sessions", "short-term-context"),
            MemoryClassificationCategory.Irrelevant => ("sector_rejected", "irrelevant"),
            MemoryClassificationCategory.SensitiveDoNotStore => ("sector_rejected", "sensitive-do-not-store"),
            _ => ("sector_knowledge", "long-term-facts"),
        };

    /// <summary>Documents the ToCategoryKey member.</summary>
    /// <param name="category">The category value.</param>
    /// <returns>The operation result.</returns>
    private static string ToCategoryKey(MemoryClassificationCategory category)
        => category switch
        {
            MemoryClassificationCategory.PersonalPreference => "personal_preference",
            MemoryClassificationCategory.LongTermFact => "long_term_fact",
            MemoryClassificationCategory.ShortTermContext => "short_term_context",
            MemoryClassificationCategory.Irrelevant => "irrelevant",
            MemoryClassificationCategory.SensitiveDoNotStore => "sensitive_do_not_store",
            _ => category.ToString().ToLowerInvariant(),
        };

    /// <summary>Documents the TryParseCategory member.</summary>
    /// <param name="categoryKey">The categoryKey value.</param>
    /// <returns>The operation result.</returns>
    private static MemoryClassificationCategory? TryParseCategory(string categoryKey)
        => categoryKey switch
        {
            "personal_preference" => MemoryClassificationCategory.PersonalPreference,
            "long_term_fact" => MemoryClassificationCategory.LongTermFact,
            "short_term_context" => MemoryClassificationCategory.ShortTermContext,
            "irrelevant" => MemoryClassificationCategory.Irrelevant,
            "sensitive_do_not_store" => MemoryClassificationCategory.SensitiveDoNotStore,
            _ => null,
        };

    /// <summary>Documents the BuildSummaryPrompt member.</summary>
    /// <param name="memories">The memories value.</param>
    /// <param name="category">The category value.</param>
    /// <returns>The operation result.</returns>
    private static string BuildSummaryPrompt(List<string> memories, MemoryClassificationCategory? category)
    {
        var builder = new StringBuilder();
        _ = builder.AppendLine("Summarise these local ReactiveMemory entries into a compact long-term memory. " +
            "Preserve stable facts and preferences. Exclude secrets and transient chatter.");
        if (category is not null)
        {
            _ = builder.AppendLine($"Category: {ToCategoryKey(category.Value)}");
        }

        for (var i = 0; i < memories.Count; i++)
        {
            _ = builder.AppendLine($"- {memories[i]}");
        }

        return builder.ToString();
    }

    /// <summary>Documents the BuildDeterministicSummary member.</summary>
    /// <param name="memories">The memories value.</param>
    /// <returns>The operation result.</returns>
    private static string BuildDeterministicSummary(IReadOnlyList<string> memories)
    {
        var unique = memories
            .Select(static item => item.Trim())
            .Where(static item => item.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaximumInferredTopics)
            .ToList();
        return string.Join(" ", unique.Select(static item => item.EndsWith('.') ? item : $"{item}."));
    }
}
