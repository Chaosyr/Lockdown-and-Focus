using Lockdown_and_Focus.Notebook;
using System.Globalization;
using System.Text;

namespace Lockdown_and_Focus.Research;

/// <summary>User-authored concept node with an optional stable link to one task-local notebook page.</summary>
/// <param name="Id">Stable node identifier; never derived from page text or another node.</param>
/// <param name="Title">Short user-entered node label.</param>
/// <param name="Description">Optional plain-text node notes; empty text is allowed.</param>
/// <param name="PageId">Optional stable notebook page identity, including <see cref="Guid.Empty"/> for the original Notes page.</param>
/// <param name="X">Horizontal board position in logical units.</param>
/// <param name="Y">Vertical board position in logical units.</param>
internal sealed record ConceptBoardNode(
    Guid Id,
    string Title,
    string Description,
    Guid? PageId,
    double X,
    double Y)
{
    /// <summary>Checks required labels, stable identity and bounded finite coordinates.</summary>
    internal bool IsValid => Id != Guid.Empty && ConceptBoard.ValidNodeText(Title) && Description is not null &&
        ConceptBoard.ValidPosition(X, Y);

    /// <summary>Readable node title used in lists and accessible labels.</summary>
    public string Display => Title;
}

/// <summary>User-authored directed relationship between two concept nodes with an explicit label.</summary>
/// <param name="Id">Stable edge identifier.</param>
/// <param name="FromNodeId">Stable identity of the source node.</param>
/// <param name="ToNodeId">Stable identity of the target node; must differ from the source.</param>
/// <param name="Label">User-entered relationship label; no relationship is inferred automatically.</param>
internal sealed record ConceptBoardEdge(Guid Id, Guid FromNodeId, Guid ToNodeId, string Label)
{
    /// <summary>Checks stable identity, distinct endpoints and a non-empty single-line label.</summary>
    internal bool IsValid => Id != Guid.Empty && FromNodeId != Guid.Empty && ToNodeId != Guid.Empty &&
        FromNodeId != ToNodeId && ConceptBoard.ValidLabel(Label);

    /// <summary>Readable relationship label used in lists and accessible labels.</summary>
    public string Display => Label;
}

/// <summary>Complete task-local concept board draft containing only explicit nodes and labeled edges.</summary>
/// <param name="Nodes">User-created concept nodes in stable display order.</param>
/// <param name="Edges">User-created labeled edges whose endpoints refer to nodes in this board.</param>
internal sealed record ConceptBoardData(ConceptBoardNode[] Nodes, ConceptBoardEdge[] Edges)
{
    /// <summary>Readable counts for compact status lines.</summary>
    public string Display => (Nodes?.Length ?? 0).ToString(CultureInfo.InvariantCulture) + " node(s) · " +
        (Edges?.Length ?? 0).ToString(CultureInfo.InvariantCulture) + " labeled edge(s)";
}

/// <summary>Whether a concept node links to no page, an existing page or a page that is no longer present.</summary>
internal enum ConceptPageState
{
    /// <summary>The node intentionally has no notebook page link.</summary>
    Unlinked,
    /// <summary>The stable page identity resolves to a current task-local page.</summary>
    Linked,
    /// <summary>The stable page identity is preserved but no current page has that identity.</summary>
    Missing
}

/// <summary>Validated visual viewport state for the concept board overview; never persisted or applied to other windows.</summary>
/// <param name="Zoom">Content scale factor within the supported limits.</param>
/// <param name="PanX">Horizontal view offset in screen units.</param>
/// <param name="PanY">Vertical view offset in screen units.</param>
internal sealed record ConceptBoardViewport(
    double Zoom = ConceptBoard.DefaultZoom,
    double PanX = 0,
    double PanY = 0)
{
    /// <summary>Checks finite values within the declared zoom and pan limits.</summary>
    internal bool IsValid => double.IsFinite(Zoom) && Zoom >= ConceptBoard.MinZoom && Zoom <= ConceptBoard.MaxZoom &&
        double.IsFinite(PanX) && Math.Abs(PanX) <= ConceptBoard.PanLimit &&
        double.IsFinite(PanY) && Math.Abs(PanY) <= ConceptBoard.PanLimit;
}

/// <summary>Pure concept-board editing, validation, viewport and accessible text-alternative rules.</summary>
internal static class ConceptBoard
{
    /// <summary>Minimum horizontal position of a node's top-left corner in board space.</summary>
    internal const double MinX = 0;
    /// <summary>Minimum vertical position of a node's top-left corner in board space.</summary>
    internal const double MinY = 0;
    /// <summary>Maximum horizontal position of a node's top-left corner in board space.</summary>
    internal const double MaxX = 860;
    /// <summary>Maximum vertical position of a node's top-left corner in board space.</summary>
    internal const double MaxY = 420;
    /// <summary>Logical width of the board space used for viewport calculations.</summary>
    internal const double BoardWidth = 900;
    /// <summary>Logical height of the board space used for viewport calculations.</summary>
    internal const double BoardHeight = 460;
    /// <summary>Default logical width of a drawn node card.</summary>
    internal const double NodeWidth = 156;
    /// <summary>Default logical height of a drawn node card for edge anchoring.</summary>
    internal const double NodeHeight = 58;
    /// <summary>Default overview zoom.</summary>
    internal const double DefaultZoom = 0.7;
    /// <summary>Minimum supported overview zoom.</summary>
    internal const double MinZoom = 0.5;
    /// <summary>Maximum supported overview zoom.</summary>
    internal const double MaxZoom = 2.0;
    /// <summary>Maximum absolute horizontal or vertical view offset.</summary>
    internal const double PanLimit = 600;
    /// <summary>Step applied by a single keyboard or button zoom adjustment.</summary>
    internal const double ZoomStep = 0.1;
    /// <summary>Step applied by a single keyboard or button pan adjustment.</summary>
    internal const double PanStep = 40;
    /// <summary>Step applied by a single keyboard or button node movement.</summary>
    internal const double MoveStep = 10;

    /// <summary>An empty valid board with no nodes, edges or inferred relationships.</summary>
    internal static ConceptBoardData Empty => new(Array.Empty<ConceptBoardNode>(), Array.Empty<ConceptBoardEdge>());

    /// <summary>Checks a single-line title or label without imposing a length ceiling.</summary>
    /// <param name="value">Candidate user-entered text.</param>
    /// <returns>True when the trimmed text is non-empty and contains no line breaks.</returns>
    internal static bool ValidLabel(string? value)
    {
        string text = value ?? "";
        return !string.IsNullOrWhiteSpace(text) && text == text.Trim() && text.IndexOfAny(new[] { '\r', '\n' }) < 0;
    }

    /// <summary>Checks a node title using the same explicit-label rules.</summary>
    /// <param name="value">Candidate title.</param>
    /// <returns>True for a non-empty trimmed single-line title.</returns>
    internal static bool ValidNodeText(string? value) => ValidLabel(value);

    /// <summary>Checks finite node coordinates inside the bounded board space.</summary>
    /// <param name="x">Horizontal coordinate.</param>
    /// <param name="y">Vertical coordinate.</param>
    /// <returns>True when both coordinates are finite and within <see cref="MinX"/>..<see cref="MaxX"/> and <see cref="MinY"/>..<see cref="MaxY"/>.</returns>
    internal static bool ValidPosition(double x, double y) =>
        double.IsFinite(x) && double.IsFinite(y) && x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;

    /// <summary>Chooses a non-overlapping starting position for a new node near the top of the board.</summary>
    /// <param name="index">Current node count or insertion index.</param>
    /// <returns>Coordinates within the bounded board space.</returns>
    internal static (double X, double Y) SuggestedPosition(int index)
    {
        int safe = Math.Max(0, index);
        int column = safe % 4;
        int row = (safe / 4) % 4;
        int layer = safe / 16;
        double x = 40 + column * 205 + (layer % 4) * 18;
        double y = 36 + row * 123 + ((layer / 4) % 4) * 14;
        return (Math.Clamp(x, MinX, MaxX), Math.Clamp(y, MinY, MaxY));
    }

    /// <summary>Creates a validated node while preserving the user-entered description text after outer trimming.</summary>
    /// <param name="id">Fresh stable node identity.</param>
    /// <param name="title">Required single-line title.</param>
    /// <param name="description">Optional plain-text description; empty text is allowed.</param>
    /// <param name="pageId">Optional stable notebook page identity; <see cref="Guid.Empty"/> means the original Notes page.</param>
    /// <param name="x">Horizontal coordinate in board space.</param>
    /// <param name="y">Vertical coordinate in board space.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Validated node, or null with an explanation.</returns>
    internal static ConceptBoardNode? CreateNode(Guid id, string? title, string? description, Guid? pageId,
        double x, double y, out string error)
    {
        error = "";
        string cleanTitle = (title ?? "").Trim();
        string cleanDescription = (description ?? "").Trim();
        if (id == Guid.Empty)
        {
            error = "A fresh node identity is required.";
            return null;
        }
        if (!ValidNodeText(cleanTitle))
        {
            error = "Enter a non-empty single-line node title.";
            return null;
        }
        if (!ValidPosition(x, y))
        {
            error = "Node position must be finite and inside the bounded board space.";
            return null;
        }
        return new ConceptBoardNode(id, cleanTitle, cleanDescription, pageId, x, y);
    }

    /// <summary>Edits a node's title, description and optional page link without changing its identity or position.</summary>
    /// <param name="original">Existing valid node.</param>
    /// <param name="title">Replacement single-line title.</param>
    /// <param name="description">Replacement optional plain-text description.</param>
    /// <param name="pageId">Replacement optional stable page identity.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated node, or null with an explanation.</returns>
    internal static ConceptBoardNode? EditNode(ConceptBoardNode? original, string? title, string? description,
        Guid? pageId, out string error)
    {
        error = "";
        if (original is not { IsValid: true })
        {
            error = "Only an existing valid node can be edited.";
            return null;
        }
        return CreateNode(original.Id, title, description, pageId, original.X, original.Y, out error);
    }

    /// <summary>Creates a validated user-labeled relationship edge.</summary>
    /// <param name="id">Fresh stable edge identity.</param>
    /// <param name="fromNodeId">Source node identity.</param>
    /// <param name="toNodeId">Target node identity; must differ from the source.</param>
    /// <param name="label">Required single-line relationship label.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Validated edge, or null with an explanation.</returns>
    internal static ConceptBoardEdge? CreateEdge(Guid id, Guid fromNodeId, Guid toNodeId, string? label, out string error)
    {
        error = "";
        string cleanLabel = (label ?? "").Trim();
        if (id == Guid.Empty)
        {
            error = "A fresh edge identity is required.";
            return null;
        }
        if (fromNodeId == Guid.Empty || toNodeId == Guid.Empty)
        {
            error = "Choose both a source node and a target node.";
            return null;
        }
        if (fromNodeId == toNodeId)
        {
            error = "A concept edge must connect two different nodes.";
            return null;
        }
        if (!ValidLabel(cleanLabel))
        {
            error = "Enter a non-empty single-line relationship label.";
            return null;
        }
        return new ConceptBoardEdge(id, fromNodeId, toNodeId, cleanLabel);
    }

    /// <summary>Validates a whole board, including stable identities, bounded positions and edge endpoints.</summary>
    /// <param name="board">Candidate board to validate or save.</param>
    /// <returns>True when every node and edge is valid and no dangling, self or duplicate edge exists.</returns>
    internal static bool ValidBoard(ConceptBoardData? board)
    {
        if (board is not { Nodes: not null, Edges: not null }) return false;
        if (!board.Nodes.All(node => node is { IsValid: true })) return false;
        if (!board.Edges.All(edge => edge is { IsValid: true })) return false;
        var nodeIds = board.Nodes.Select(node => node.Id).ToHashSet();
        var edgeIds = board.Edges.Select(edge => edge.Id).ToHashSet();
        if (nodeIds.Count != board.Nodes.Length || edgeIds.Count != board.Edges.Length) return false;
        if (nodeIds.Overlaps(edgeIds)) return false;
        for (int index = 0; index < board.Edges.Length; index++)
        {
            ConceptBoardEdge edge = board.Edges[index];
            if (!nodeIds.Contains(edge.FromNodeId) || !nodeIds.Contains(edge.ToNodeId)) return false;
            for (int previous = 0; previous < index; previous++)
            {
                if (SameEndpointPair(board.Edges[previous], edge)) return false;
            }
        }
        return true;
    }

    /// <summary>Compares two board snapshots in stored order for stale-snapshot checks.</summary>
    /// <param name="first">Original board snapshot.</param>
    /// <param name="second">Current or updated board snapshot.</param>
    /// <returns>True when nodes and edges match in order and value.</returns>
    internal static bool SameBoard(ConceptBoardData? first, ConceptBoardData? second) =>
        first is { Nodes: not null, Edges: not null } && second is { Nodes: not null, Edges: not null } &&
        first.Nodes.SequenceEqual(second.Nodes) && first.Edges.SequenceEqual(second.Edges);

    /// <summary>Adds a validated node to the draft without changing existing nodes or edges.</summary>
    /// <param name="board">Current valid board draft.</param>
    /// <param name="node">Validated new node.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated board, or null with an explanation.</returns>
    internal static ConceptBoardData? AddNode(ConceptBoardData? board, ConceptBoardNode? node, out string error)
    {
        error = "";
        if (!ValidBoard(board))
        {
            error = "The concept board draft is not valid.";
            return null;
        }
        if (node is not { IsValid: true })
        {
            error = "Only a valid node can be added.";
            return null;
        }
        if (board!.Nodes.Any(existing => existing.Id == node.Id) || board.Edges.Any(edge => edge.Id == node.Id))
        {
            error = "A node or edge with this identity already exists.";
            return null;
        }
        return new ConceptBoardData(board.Nodes.Append(node).ToArray(), board.Edges.ToArray());
    }

    /// <summary>Replaces one node in the draft while preserving its identity, order and all edges.</summary>
    /// <param name="board">Current valid board draft.</param>
    /// <param name="node">Validated replacement node.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated board, or null with an explanation.</returns>
    internal static ConceptBoardData? UpdateNode(ConceptBoardData? board, ConceptBoardNode? node, out string error)
    {
        error = "";
        if (!ValidBoard(board) || node is not { IsValid: true })
        {
            error = "The concept board or replacement node is not valid.";
            return null;
        }
        if (!board!.Nodes.Any(existing => existing.Id == node.Id))
        {
            error = "The selected node no longer exists in this draft.";
            return null;
        }
        var updated = new ConceptBoardData(
            board.Nodes.Select(existing => existing.Id == node.Id ? node : existing).ToArray(),
            board.Edges.ToArray());
        if (!ValidBoard(updated))
        {
            error = "The updated concept board is not valid.";
            return null;
        }
        return updated;
    }

    /// <summary>Deletes one node and its incident edges only after explicit confirmation.</summary>
    /// <param name="board">Current valid board draft.</param>
    /// <param name="nodeId">Stable identity of the node to delete.</param>
    /// <param name="confirmed">Whether the user explicitly confirmed deletion.</param>
    /// <param name="error">Visible validation or confirmation reason on failure.</param>
    /// <param name="removedEdges">Number of incident edges removed with the node.</param>
    /// <returns>Updated board, or null when deletion was not confirmed or the node is missing.</returns>
    internal static ConceptBoardData? DeleteNode(ConceptBoardData? board, Guid nodeId, bool confirmed,
        out string error, out int removedEdges)
    {
        error = "";
        removedEdges = 0;
        if (!ValidBoard(board))
        {
            error = "The concept board draft is not valid.";
            return null;
        }
        if (!board!.Nodes.Any(node => node.Id == nodeId))
        {
            error = "The selected node no longer exists in this draft.";
            return null;
        }
        if (!confirmed)
        {
            error = "Deleting a concept node requires explicit confirmation.";
            return null;
        }
        ConceptBoardEdge[] remaining = board.Edges.Where(edge => edge.FromNodeId != nodeId && edge.ToNodeId != nodeId).ToArray();
        removedEdges = board.Edges.Length - remaining.Length;
        return new ConceptBoardData(board.Nodes.Where(node => node.Id != nodeId).ToArray(), remaining);
    }

    /// <summary>Adds a validated labeled edge and rejects dangling, self or duplicate relationships.</summary>
    /// <param name="board">Current valid board draft.</param>
    /// <param name="edge">Validated new edge.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated board, or null with an explanation.</returns>
    internal static ConceptBoardData? AddEdge(ConceptBoardData? board, ConceptBoardEdge? edge, out string error)
    {
        error = "";
        if (!ValidBoard(board))
        {
            error = "The concept board draft is not valid.";
            return null;
        }
        if (edge is not { IsValid: true })
        {
            error = "Only a valid labeled edge can be added.";
            return null;
        }
        if (!board!.Nodes.Any(node => node.Id == edge.FromNodeId) || !board.Nodes.Any(node => node.Id == edge.ToNodeId))
        {
            error = "Both edge endpoints must be nodes in this draft.";
            return null;
        }
        if (board.Nodes.Any(node => node.Id == edge.Id) || board.Edges.Any(existing => existing.Id == edge.Id))
        {
            error = "A node or edge with this identity already exists.";
            return null;
        }
        if (board.Edges.Any(existing => SameEndpointPair(existing, edge)))
        {
            error = "A labeled edge already connects these two nodes. Delete it before adding another relationship.";
            return null;
        }
        return new ConceptBoardData(board.Nodes.ToArray(), board.Edges.Append(edge).ToArray());
    }

    /// <summary>Deletes one labeled edge only after explicit confirmation without changing nodes or pages.</summary>
    /// <param name="board">Current valid board draft.</param>
    /// <param name="edgeId">Stable identity of the edge to delete.</param>
    /// <param name="confirmed">Whether the user explicitly confirmed deletion.</param>
    /// <param name="error">Visible validation or confirmation reason on failure.</param>
    /// <returns>Updated board, or null when deletion was not confirmed or the edge is missing.</returns>
    internal static ConceptBoardData? DeleteEdge(ConceptBoardData? board, Guid edgeId, bool confirmed, out string error)
    {
        error = "";
        if (!ValidBoard(board))
        {
            error = "The concept board draft is not valid.";
            return null;
        }
        if (!board!.Edges.Any(edge => edge.Id == edgeId))
        {
            error = "The selected edge no longer exists in this draft.";
            return null;
        }
        if (!confirmed)
        {
            error = "Deleting a labeled edge requires explicit confirmation.";
            return null;
        }
        return new ConceptBoardData(board.Nodes.ToArray(), board.Edges.Where(edge => edge.Id != edgeId).ToArray());
    }

    /// <summary>Moves one node by a finite delta and clamps its position to the bounded board space.</summary>
    /// <param name="board">Current valid board draft.</param>
    /// <param name="nodeId">Stable identity of the node to move.</param>
    /// <param name="deltaX">Horizontal movement delta.</param>
    /// <param name="deltaY">Vertical movement delta.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated board with the clamped node position, or null with an explanation.</returns>
    internal static ConceptBoardData? NudgeNode(ConceptBoardData? board, Guid nodeId, double deltaX, double deltaY,
        out string error)
    {
        error = "";
        if (!ValidBoard(board))
        {
            error = "The concept board draft is not valid.";
            return null;
        }
        if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY))
        {
            error = "Node movement must use finite offsets.";
            return null;
        }
        ConceptBoardNode? node = board!.Nodes.FirstOrDefault(existing => existing.Id == nodeId);
        if (node is null)
        {
            error = "The selected node no longer exists in this draft.";
            return null;
        }
        double x = Math.Clamp(node.X + deltaX, MinX, MaxX);
        double y = Math.Clamp(node.Y + deltaY, MinY, MaxY);
        return UpdateNode(board, node with { X = x, Y = y }, out error);
    }

    /// <summary>Returns a linked notebook page only when its stable identity still exists in the supplied current pages.</summary>
    /// <param name="node">Node whose optional page link is resolved.</param>
    /// <param name="pages">Current task-local notebook pages; never queried outside the active task.</param>
    /// <returns>Current linked page, or null when unlinked or missing; identity is never rewritten.</returns>
    internal static NotebookPage? FindLinkedPage(ConceptBoardNode? node, IEnumerable<NotebookPage>? pages)
    {
        Guid? linked = node?.PageId;
        if (linked is null || pages is null) return null;
        Guid pageId = linked.Value;
        return pages.FirstOrDefault(page => page.Id == pageId);
    }

    /// <summary>Reports whether a node has no link, a verified current page link or an honestly missing link.</summary>
    /// <param name="node">Node to inspect.</param>
    /// <param name="pages">Current task-local notebook pages.</param>
    /// <returns>Unlinked, Linked or Missing based only on stored identity.</returns>
    internal static ConceptPageState PageState(ConceptBoardNode? node, IEnumerable<NotebookPage>? pages)
    {
        if (node?.PageId is null) return ConceptPageState.Unlinked;
        return FindLinkedPage(node, pages) is null ? ConceptPageState.Missing : ConceptPageState.Linked;
    }

    /// <summary>Formats one node label with honest page-link state for lists and text alternatives.</summary>
    /// <param name="node">Node to label.</param>
    /// <param name="pages">Current task-local notebook pages.</param>
    /// <returns>Readable title followed by linked, missing or unlinked status.</returns>
    internal static string NodeLabel(ConceptBoardNode? node, IEnumerable<NotebookPage>? pages)
    {
        if (node is null) return "No node selected.";
        string page = PageState(node, pages) switch
        {
            ConceptPageState.Linked => "linked page: " + (FindLinkedPage(node, pages)?.Title ?? ""),
            ConceptPageState.Missing => "missing linked page " + node.PageId!.Value.ToString("D"),
            _ => "no linked page"
        };
        return node.Title + " · " + page;
    }

    /// <summary>Formats a labeled edge using current node titles without inferring or normalizing its meaning.</summary>
    /// <param name="edge">Edge to label.</param>
    /// <param name="board">Board supplying endpoint node titles.</param>
    /// <returns>Readable source, target and user-entered relationship label.</returns>
    internal static string EdgeLabel(ConceptBoardEdge? edge, ConceptBoardData? board)
    {
        if (edge is null) return "No edge selected.";
        string from = board?.Nodes?.FirstOrDefault(node => node.Id == edge.FromNodeId)?.Title ?? "(missing node)";
        string to = board?.Nodes?.FirstOrDefault(node => node.Id == edge.ToNodeId)?.Title ?? "(missing node)";
        return from + " -> " + to + " · " + edge.Label;
    }

    /// <summary>Returns concise node, edge and page-link counts with an explicit no-inference boundary.</summary>
    /// <param name="board">Board draft to summarize.</param>
    /// <param name="pages">Current task-local notebook pages for honest link counts.</param>
    /// <returns>Readable summary for status text and copying.</returns>
    internal static string Summary(ConceptBoardData? board, IEnumerable<NotebookPage>? pages)
    {
        ConceptBoardNode[] nodes = board?.Nodes ?? Array.Empty<ConceptBoardNode>();
        ConceptBoardEdge[] edges = board?.Edges ?? Array.Empty<ConceptBoardEdge>();
        NotebookPage[] current = pages?.ToArray() ?? Array.Empty<NotebookPage>();
        int linked = nodes.Count(node => PageState(node, current) == ConceptPageState.Linked);
        int missing = nodes.Count(node => PageState(node, current) == ConceptPageState.Missing);
        return $"{nodes.Length.ToString("N0", CultureInfo.InvariantCulture)} node(s) · " +
            $"{edges.Length.ToString("N0", CultureInfo.InvariantCulture)} labeled edge(s) · " +
            $"{linked.ToString("N0", CultureInfo.InvariantCulture)} linked page(s) · " +
            $"{missing.ToString("N0", CultureInfo.InvariantCulture)} missing link(s) · " +
            "User-authored only; no automatic relationships or semantic claims.";
    }

    /// <summary>Builds a complete plain-text list alternative for every node, page-link state and labeled edge.</summary>
    /// <param name="board">Board draft to describe; malformed drafts are reported without throwing.</param>
    /// <param name="pages">Current task-local notebook pages for verified page titles and missing-link state.</param>
    /// <returns>Accessible text representation of the complete board.</returns>
    internal static string TextAlternative(ConceptBoardData? board, IEnumerable<NotebookPage>? pages)
    {
        ConceptBoardNode[] nodes = board?.Nodes ?? Array.Empty<ConceptBoardNode>();
        ConceptBoardEdge[] edges = board?.Edges ?? Array.Empty<ConceptBoardEdge>();
        NotebookPage[] current = pages?.ToArray() ?? Array.Empty<NotebookPage>();
        var output = new StringBuilder();
        output.AppendLine("Concept board text alternative");
        output.AppendLine("User-authored nodes and labeled edges only. No automatic relationships, semantic analysis or inferred conclusions are present.");
        output.AppendLine();
        output.AppendLine("Nodes (" + nodes.Length.ToString("N0", CultureInfo.InvariantCulture) + "):");
        if (nodes.Length == 0) output.AppendLine("- No nodes.");
        foreach (ConceptBoardNode node in nodes)
        {
            if (node is null) continue;
            output.Append("- ").Append(NodeLabel(node, current)).Append(" · position (")
                .Append(node.X.ToString("0.##", CultureInfo.InvariantCulture)).Append(", ")
                .Append(node.Y.ToString("0.##", CultureInfo.InvariantCulture)).Append(") · id ")
                .AppendLine(node.Id.ToString("D"));
            if (!string.IsNullOrWhiteSpace(node.Description))
            {
                string description = node.Description.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
                output.Append("  Description: ").AppendLine(description.Replace("\n", "\n  ", StringComparison.Ordinal));
            }
        }
        output.AppendLine();
        output.AppendLine("Labeled edges (" + edges.Length.ToString("N0", CultureInfo.InvariantCulture) + "):");
        if (edges.Length == 0) output.AppendLine("- No labeled edges.");
        foreach (ConceptBoardEdge edge in edges)
        {
            if (edge is null) continue;
            output.Append("- ").Append(EdgeLabel(edge, board)).Append(" · id ").AppendLine(edge.Id.ToString("D"));
        }
        return output.ToString();
    }

    /// <summary>Normalizes a viewport to the supported zoom and pan limits.</summary>
    /// <param name="viewport">Candidate viewport, possibly null or out of range.</param>
    /// <returns>A finite valid viewport for drawing only; never saved or applied to another window.</returns>
    internal static ConceptBoardViewport NormalizeViewport(ConceptBoardViewport? viewport)
    {
        if (viewport is null) return new ConceptBoardViewport();
        double zoom = double.IsFinite(viewport.Zoom)
            ? Math.Clamp(viewport.Zoom, MinZoom, MaxZoom)
            : DefaultZoom;
        double panX = double.IsFinite(viewport.PanX) ? Math.Clamp(viewport.PanX, -PanLimit, PanLimit) : 0;
        double panY = double.IsFinite(viewport.PanY) ? Math.Clamp(viewport.PanY, -PanLimit, PanLimit) : 0;
        return new ConceptBoardViewport(zoom, panX, panY);
    }

    /// <summary>Adjusts zoom by a delta while preserving pan and clamping to supported limits.</summary>
    /// <param name="viewport">Current viewport.</param>
    /// <param name="delta">Zoom delta; non-finite values are ignored.</param>
    /// <returns>Updated clamped viewport.</returns>
    internal static ConceptBoardViewport ZoomBy(ConceptBoardViewport? viewport, double delta)
    {
        ConceptBoardViewport current = NormalizeViewport(viewport);
        if (!double.IsFinite(delta)) return current;
        return NormalizeViewport(current with { Zoom = current.Zoom + delta });
    }

    /// <summary>Adjusts horizontal and vertical view offset while clamping to supported limits.</summary>
    /// <param name="viewport">Current viewport.</param>
    /// <param name="deltaX">Horizontal pan delta; non-finite values are ignored.</param>
    /// <param name="deltaY">Vertical pan delta; non-finite values are ignored.</param>
    /// <returns>Updated clamped viewport.</returns>
    internal static ConceptBoardViewport PanBy(ConceptBoardViewport? viewport, double deltaX, double deltaY)
    {
        ConceptBoardViewport current = NormalizeViewport(viewport);
        double x = double.IsFinite(deltaX) ? current.PanX + deltaX : current.PanX;
        double y = double.IsFinite(deltaY) ? current.PanY + deltaY : current.PanY;
        return NormalizeViewport(current with { PanX = x, PanY = y });
    }

    /// <summary>Projects a node's board position into the visual viewport without modifying stored coordinates.</summary>
    /// <param name="node">Node to project.</param>
    /// <param name="viewport">Current viewport; normalized before use.</param>
    /// <returns>Screen-space top-left coordinates for rendering only.</returns>
    internal static (double X, double Y) Project(ConceptBoardNode? node, ConceptBoardViewport? viewport)
    {
        ConceptBoardViewport current = NormalizeViewport(viewport);
        if (node is null) return (current.PanX, current.PanY);
        return (node.X * current.Zoom + current.PanX, node.Y * current.Zoom + current.PanY);
    }

    private static bool SameEndpointPair(ConceptBoardEdge first, ConceptBoardEdge second) =>
        (first.FromNodeId == second.FromNodeId && first.ToNodeId == second.ToNodeId) ||
        (first.FromNodeId == second.ToNodeId && first.ToNodeId == second.FromNodeId);
}
