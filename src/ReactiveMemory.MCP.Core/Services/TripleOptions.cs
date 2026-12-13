// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Specifies the validity and provenance of a knowledge-graph fact.</summary>
[System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
public sealed class TripleOptions
{
    /// <summary>Gets the optional start of the validity period.</summary>
    public string? ValidFrom { get; init; }

    /// <summary>Gets the optional end of the validity period.</summary>
    public string? ValidTo { get; init; }

    /// <summary>Gets the confidence assigned to the fact.</summary>
    public double Confidence { get; init; } = 1;

    /// <summary>Gets the optional originating memory vault.</summary>
    public string? SourceCloset { get; init; }

    /// <summary>Gets the optional originating file.</summary>
    public string? SourceFile { get; init; }

    /// <summary>Gets the debugger display text.</summary>
    [System.Diagnostics.DebuggerBrowsable(System.Diagnostics.DebuggerBrowsableState.Never)]
    private string DebuggerDisplay
    {
        get
        {
            return GetType().Name;
        }
    }
}
