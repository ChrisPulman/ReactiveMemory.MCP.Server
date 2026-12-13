// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Describes an explicit connection between two memory locations.</summary>
[System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
public sealed class CreateTunnelRequest
{
    /// <summary>Gets the source project sector.</summary>
    public required string SourceSector { get; init; }

    /// <summary>Gets the source vault.</summary>
    public required string SourceVault { get; init; }

    /// <summary>Gets the target project sector.</summary>
    public required string TargetSector { get; init; }

    /// <summary>Gets the target vault.</summary>
    public required string TargetVault { get; init; }

    /// <summary>Gets the relationship type.</summary>
    public string TunnelType { get; init; } = "reference";

    /// <summary>Gets an optional relationship description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the creating agent.</summary>
    public string? CreatedBy { get; init; }

    /// <summary>Gets an optional source drawer identifier.</summary>
    public string? SourceDrawerId { get; init; }

    /// <summary>Gets an optional target drawer identifier.</summary>
    public string? TargetDrawerId { get; init; }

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
