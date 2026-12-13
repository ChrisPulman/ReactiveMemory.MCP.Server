// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text;
using ReactiveMemory.MCP.Core.Models;

namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Implements memory pruning operations.</summary>
public sealed partial class ReactiveMemoryService
{
    /// <summary>Documents the BuildPruneRecommendations member.</summary>
    /// <param name="drawers">The drawers value.</param>
    /// <param name="duplicateThreshold">The duplicateThreshold value.</param>
    /// <param name="shortTermRetentionDays">The shortTermRetentionDays value.</param>
    /// <returns>The operation result.</returns>
    private static List<MemoryPruneRecommendation> BuildPruneRecommendations(
        List<DrawerRecord> drawers,
        double duplicateThreshold,
        int shortTermRetentionDays)
    {
        var recommendations = new List<MemoryPruneRecommendation>();
        var boundedThreshold = double.IsNaN(duplicateThreshold)
            ? DefaultPruneDuplicateThreshold
            : Math.Clamp(duplicateThreshold, 0, 1);
        var boundedRetentionDays = Math.Max(0, shortTermRetentionDays);
        var comparisons = drawers.Select(static drawer => new PruneText(NormalizeForDuplicate(drawer.Text))).ToArray();
        var preferences = new Dictionary<(string Subject, bool Positive), string>();

        for (var i = 0; i < drawers.Count; i++)
        {
            var drawer = drawers[i];
            var current = comparisons[i];
            string? contradictedDrawerId = null;
            if (TryExtractPreferenceIntent(current.Normalized, out var subject, out var positive))
            {
                _ = preferences.TryGetValue((subject, !positive), out contradictedDrawerId);
                _ = preferences.TryAdd((subject, positive), drawer.Id);
            }

            var retentionRecommendation = GetRetentionRecommendation(
                drawer,
                boundedRetentionDays,
                contradictedDrawerId);
            if (retentionRecommendation is not null)
            {
                recommendations.Add(retentionRecommendation);
                continue;
            }

            for (var j = 0; j < i; j++)
            {
                var candidate = drawers[j];
                var duplicateScore = current.SymmetricScore(comparisons[j]);
                if (duplicateScore < boundedThreshold)
                {
                    continue;
                }

                recommendations.Add(new(
                    drawer.Id,
                    MemoryPruneReason.Duplicate,
                    DeleteAction,
                    candidate.Id,
                    duplicateScore,
                    $"Near-duplicate of {candidate.Id}."));
                break;
            }
        }

        return recommendations;
    }

    /// <summary>Finds a classification or preference recommendation before duplicate scoring.</summary>
    /// <param name="drawer">The candidate memory.</param>
    /// <param name="retentionDays">The short-term retention period.</param>
    /// <param name="contradictedDrawerId">The earliest conflicting preference, if one exists.</param>
    /// <returns>The first applicable recommendation.</returns>
    private static MemoryPruneRecommendation? GetRetentionRecommendation(
        DrawerRecord drawer,
        int retentionDays,
        string? contradictedDrawerId)
    {
        if (IsIrrelevantDrawer(drawer))
        {
            return new(
                drawer.Id,
                MemoryPruneReason.Irrelevant,
                DeleteAction,
                null,
                IrrelevantPruneConfidence,
                "Stored drawer is explicitly irrelevant or non-memory chatter.");
        }

        if (IsStaleShortTermContext(drawer, retentionDays))
        {
            return new(
                drawer.Id,
                MemoryPruneReason.StaleShortTermContext,
                DeleteAction,
                null,
                StaleContextPruneConfidence,
                $"Short-term context is older than the {retentionDays}-day retention policy.");
        }

        return contradictedDrawerId is null
            ? null
            : new(
                drawer.Id,
                MemoryPruneReason.Contradiction,
                "review",
                contradictedDrawerId,
                ContradictionPruneConfidence,
                $"Contradicts earlier memory {contradictedDrawerId}; "
                    + "recommend human review before deleting either record.");
    }

    /// <summary>Documents the IsIrrelevantDrawer member.</summary>
    /// <param name="drawer">The drawer value.</param>
    /// <returns>The operation result.</returns>
    private static bool IsIrrelevantDrawer(DrawerRecord drawer)
        => string.Equals(drawer.ClassificationCategory, "irrelevant", StringComparison.OrdinalIgnoreCase)
            || IsIrrelevant(drawer.Text.ToLowerInvariant());

    /// <summary>Documents the IsStaleShortTermContext member.</summary>
    /// <param name="drawer">The drawer value.</param>
    /// <param name="retentionDays">The retentionDays value.</param>
    /// <returns>The operation result.</returns>
    private static bool IsStaleShortTermContext(DrawerRecord drawer, int retentionDays)
        => string.Equals(drawer.ClassificationCategory, "short_term_context", StringComparison.OrdinalIgnoreCase)
            && (!DateTimeOffset.TryParse(drawer.FiledAt, out var filedAt)
                || DateTimeOffset.UtcNow - filedAt.ToUniversalTime() >= TimeSpan.FromDays(retentionDays));

    /// <summary>Documents the TryExtractPreferenceIntent member.</summary>
    /// <param name="normalized">The normalized memory text.</param>
    /// <param name="subject">The subject value.</param>
    /// <param name="positive">The positive value.</param>
    /// <returns>The operation result.</returns>
    private static bool TryExtractPreferenceIntent(string normalized, out string subject, out bool positive)
    {
        subject = string.Empty;
        positive = true;

        const string preferPrefix = "i prefer ";
        const string userPrefersPrefix = "user prefers ";
        const string dislikePrefix = "i dislike ";
        const string userDislikesPrefix = "user dislikes ";

        if (normalized.StartsWith(preferPrefix, StringComparison.Ordinal))
        {
            subject = normalized[preferPrefix.Length..];
            positive = true;
            return subject.Length > 0;
        }

        if (normalized.StartsWith(userPrefersPrefix, StringComparison.Ordinal))
        {
            subject = normalized[userPrefersPrefix.Length..];
            positive = true;
            return subject.Length > 0;
        }

        if (normalized.StartsWith(dislikePrefix, StringComparison.Ordinal))
        {
            subject = normalized[dislikePrefix.Length..];
            positive = false;
            return subject.Length > 0;
        }

        if (!normalized.StartsWith(userDislikesPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        subject = normalized[userDislikesPrefix.Length..];
        positive = false;
        return subject.Length > 0;
    }

    /// <summary>Creates a stable drawer identifier from its full location and content.</summary>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="legacy">Whether to use the identifier format from earlier releases.</param>
    /// <returns>The stable drawer identifier.</returns>
    private static string CreateEntryId(string sector, string vault, string content, bool legacy)
    {
        var hashInput = legacy
            ? sector + vault + content[..Math.Min(content.Length, LegacyDrawerIdContentLength)]
            : string.Join('\0', sector, vault, content);
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(hashInput));
        var hash = Convert.ToHexStringLower(hashBytes)[..StableIdHashLength];
        return $"drawer_{KnowledgeGraphStore.ToEntityId(sector)}_{KnowledgeGraphStore.ToEntityId(vault)}_{hash}";
    }

    /// <summary>Documents the CreateTunnelId member.</summary>
    /// <param name="sourceSector">The sourceSector value.</param>
    /// <param name="sourceVault">The sourceVault value.</param>
    /// <param name="targetSector">The targetSector value.</param>
    /// <param name="targetVault">The targetVault value.</param>
    /// <returns>The operation result.</returns>
    private static string CreateTunnelId(
        string sourceSector,
        string sourceVault,
        string targetSector,
        string targetVault)
    {
        var ordered = new[]
        {
            $"{sourceSector}/{sourceVault}",
            $"{targetSector}/{targetVault}",
        };
        Array.Sort(ordered, StringComparer.Ordinal);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("::", ordered)));
        return $"tunnel_{Convert.ToHexStringLower(hash)[..StableIdHashLength]}";
    }
}
