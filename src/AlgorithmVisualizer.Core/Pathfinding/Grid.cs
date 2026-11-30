namespace AlgorithmVisualizer.Core.Pathfinding;

public enum Cell : byte
{
    Empty = 0,
    Wall = 1,

    /// <summary>Walkable, but entering it costs <see cref="Grid.MudCost"/> instead of 1.</summary>
    Mud = 2,
}

/// <summary>A rectangular grid of cells, addressed by index = y * Width + x.</summary>
public sealed class Grid
{
    public const int MudCost = 5;

    public Grid(int width, int height, byte[]? cells = null, int start = -1, int target = -1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 3);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 3);
        if (cells is not null && cells.Length != width * height)
        {
            throw new ArgumentException("Cell count does not match the grid size.", nameof(cells));
        }

        Width = width;
        Height = height;
        Cells = cells is null ? new Cell[width * height] : [.. cells.Select(c => (Cell)c)];
        Start = start >= 0 ? start : Index(1, height / 2);
        Target = target >= 0 ? target : Index(width - 2, height / 2);
    }

    public int Width { get; }

    public int Height { get; }

    public Cell[] Cells { get; }

    public int Start { get; set; }

    public int Target { get; set; }

    public int Count => Cells.Length;

    public int Index(int x, int y) => (y * Width) + x;

    public int X(int index) => index % Width;

    public int Y(int index) => index / Width;

    public bool IsWalkable(int index) => Cells[index] != Cell.Wall;

    public int CostToEnter(int index) => Cells[index] == Cell.Mud ? MudCost : 1;

    public int Manhattan(int a, int b) => Math.Abs(X(a) - X(b)) + Math.Abs(Y(a) - Y(b));

    /// <summary>Walkable neighbours in a fixed order: up, right, down, left.</summary>
    public IEnumerable<int> Neighbors(int index)
    {
        int x = X(index), y = Y(index);
        if (y > 0 && IsWalkable(index - Width))
        {
            yield return index - Width;
        }

        if (x < Width - 1 && IsWalkable(index + 1))
        {
            yield return index + 1;
        }

        if (y < Height - 1 && IsWalkable(index + Width))
        {
            yield return index + Width;
        }

        if (x > 0 && IsWalkable(index - 1))
        {
            yield return index - 1;
        }
    }

    public byte[] CellsAsBytes() => [.. Cells.Select(c => (byte)c)];

    public Grid Clone() => new(Width, Height, CellsAsBytes(), Start, Target);
}
