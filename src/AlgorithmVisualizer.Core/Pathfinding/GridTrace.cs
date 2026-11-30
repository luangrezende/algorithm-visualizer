namespace AlgorithmVisualizer.Core.Pathfinding;

/// <summary>One recorded change on the grid. Stored as two ints: op, cell.</summary>
public enum GridOp
{
    /// <summary>Cell entered the frontier (queued, but not expanded yet).</summary>
    Open = 0,

    /// <summary>Cell was expanded (visited).</summary>
    Close = 1,

    /// <summary>Cell is part of the final path.</summary>
    Path = 2,

    Wall = 3,
    Clear = 4,
    Mud = 5,

    /// <summary>Every cell became a wall at once (the cell value is ignored).</summary>
    FillWalls = 6,
}

public sealed class GridRecorder
{
    private readonly List<int> _steps = [];

    public void Add(GridOp op, int cell)
    {
        _steps.Add((int)op);
        _steps.Add(cell);
    }

    public int[] ToArray() => [.. _steps];
}

public sealed record SearchResult(
    string AlgorithmId,
    int[] Steps,
    bool Found,
    int Visited,
    int PathCells,
    int PathCost);

public sealed record MazeResult(int[] Steps, Grid Grid);
