// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Abstractions;
using ReactiveMemory.MCP.Core.Entities;
using ReactiveMemory.MCP.Core.Storage;

namespace ReactiveMemory.MCP.Core.Services;

/// <summary>Groups the persistent stores used by the memory service.</summary>
[System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
public sealed class MemoryStores
{
    /// <summary>Gets the verbatim drawer store.</summary>
    public required DrawerStore DrawerStore { get; init; }

    /// <summary>Gets the full-content vector index.</summary>
    public required IVectorStore VectorStore { get; init; }

    /// <summary>Gets the compact relay vector index.</summary>
    public required IVectorStore RelayVectorStore { get; init; }

    /// <summary>Gets the temporal knowledge graph.</summary>
    public required KnowledgeGraphStore KnowledgeGraphStore { get; init; }

    /// <summary>Gets the mutation audit log.</summary>
    public required WriteAheadLog WriteAheadLog { get; init; }

    /// <summary>Gets the explicit tunnel store.</summary>
    public required ExplicitTunnelStore ExplicitTunnelStore { get; init; }

    /// <summary>Gets the checkpoint state store.</summary>
    public required HookStateStore HookStateStore { get; init; }

    /// <summary>Gets the learned entity registry.</summary>
    public required EntityRegistry EntityRegistry { get; init; }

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
