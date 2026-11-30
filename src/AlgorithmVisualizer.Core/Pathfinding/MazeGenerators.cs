namespace AlgorithmVisualizer.Core.Pathfinding;

/// <summary>
/// Builds a new layout on a copy of the grid and records every change, so the UI can animate the construction.
/// Mazes use odd coordinates for corridors, so start and target are snapped to odd cells first.
/// </summary>
public abstract class MazeGenerator
{
    public abstract string Id { get; }

    public abstract string Name { get; }

    public MazeResult Generate(Grid source, int seed)
    {
        ArgumentNullException.ThrowIfNull(source);
        var grid = source.Clone();
        grid.Start = SnapToOdd(grid, grid.Start);
        grid.Target = SnapToOdd(grid, grid.Target);
        if (grid.Target == grid.Start)
        {
            grid.Target = grid.Index(OddBelow(grid.Width - 2), OddBelow(grid.Height - 2));
        }

        var recorder = new GridRecorder();
        Build(grid, new Random(seed), recorder);
        foreach (var keep in new[] { grid.Start, grid.Target })
        {
            if (grid.Cells[keep] != Cell.Empty)
            {
                Set(grid, recorder, keep, Cell.Empty);
            }
        }

        return new MazeResult(recorder.ToArray(), grid);
    }

    protected abstract void Build(Grid grid, Random rnd, GridRecorder recorder);

    protected static void Set(Grid grid, GridRecorder recorder, int cell, Cell value)
    {
        grid.Cells[cell] = value;
        recorder.Add(
            value switch
            {
                Cell.Wall => GridOp.Wall,
                Cell.Mud => GridOp.Mud,
                _ => GridOp.Clear,
            },
            cell);
    }

    protected static void ClearAll(Grid grid, GridRecorder recorder)
    {
        for (var i = 0; i < grid.Count; i++)
        {
            if (grid.Cells[i] != Cell.Empty)
            {
                Set(grid, recorder, i, Cell.Empty);
            }
        }
    }

    protected static void FillWalls(Grid grid, GridRecorder recorder)
    {
        Array.Fill(grid.Cells, Cell.Wall);
        recorder.Add(GridOp.FillWalls, 0);
    }

    protected static int OddBelow(int v) => v % 2 == 1 ? v : v - 1;

    private static int SnapToOdd(Grid grid, int cell)
    {
        var x = Math.Clamp(OddBelow(grid.X(cell)), 1, OddBelow(grid.Width - 2));
        var y = Math.Clamp(OddBelow(grid.Y(cell)), 1, OddBelow(grid.Height - 2));
        return grid.Index(x, y);
    }
}

public sealed class RecursiveBacktracker : MazeGenerator
{
    public override string Id => "backtracker";
    public override string Name => "Maze: recursive backtracker";

    protected override void Build(Grid grid, Random rnd, GridRecorder recorder)
    {
        FillWalls(grid, recorder);
        var stack = new Stack<int>();
        var first = grid.Start;
        Set(grid, recorder, first, Cell.Empty);
        stack.Push(first);
        while (stack.TryPeek(out var cell))
        {
            var options = MazeMath.CellsTwoAway(grid, cell).Where(n => grid.Cells[n] == Cell.Wall).ToList();
            if (options.Count == 0)
            {
                stack.Pop();
                continue;
            }

            var next = options[rnd.Next(options.Count)];
            Set(grid, recorder, MazeMath.Between(grid, cell, next), Cell.Empty);
            Set(grid, recorder, next, Cell.Empty);
            stack.Push(next);
        }
    }
}

public sealed class RandomizedPrim : MazeGenerator
{
    public override string Id => "prim";
    public override string Name => "Maze: randomized Prim";

    protected override void Build(Grid grid, Random rnd, GridRecorder recorder)
    {
        FillWalls(grid, recorder);
        var inMaze = new bool[grid.Count];
        var frontier = new List<int>();
        var queued = new bool[grid.Count];

        void Carve(int cell)
        {
            inMaze[cell] = true;
            Set(grid, recorder, cell, Cell.Empty);
            foreach (var n in MazeMath.CellsTwoAway(grid, cell))
            {
                if (!inMaze[n] && !queued[n])
                {
                    queued[n] = true;
                    frontier.Add(n);
                }
            }
        }

        Carve(grid.Start);
        while (frontier.Count > 0)
        {
            var i = rnd.Next(frontier.Count);
            var cell = frontier[i];
            frontier[i] = frontier[^1];
            frontier.RemoveAt(frontier.Count - 1);

            var links = MazeMath.CellsTwoAway(grid, cell).Where(n => inMaze[n]).ToList();
            var link = links[rnd.Next(links.Count)];
            Set(grid, recorder, MazeMath.Between(grid, cell, link), Cell.Empty);
            Carve(cell);
        }
    }
}

public sealed class RecursiveDivision : MazeGenerator
{
    public override string Id => "division";
    public override string Name => "Maze: recursive division";

    protected override void Build(Grid grid, Random rnd, GridRecorder recorder)
    {
        ClearAll(grid, recorder);
        for (var x = 0; x < grid.Width; x++)
        {
            Set(grid, recorder, grid.Index(x, 0), Cell.Wall);
            Set(grid, recorder, grid.Index(x, grid.Height - 1), Cell.Wall);
        }

        for (var y = 1; y < grid.Height - 1; y++)
        {
            Set(grid, recorder, grid.Index(0, y), Cell.Wall);
            Set(grid, recorder, grid.Index(grid.Width - 1, y), Cell.Wall);
        }

        Divide(grid, rnd, recorder, 1, 1, OddBelow(grid.Width - 2), OddBelow(grid.Height - 2));
    }

    /// <summary>Splits the open chamber [x0..x1] x [y0..y1] (odd bounds) with one wall that has a single gap.</summary>
    private static void Divide(Grid grid, Random rnd, GridRecorder recorder, int x0, int y0, int x1, int y1)
    {
        int w = x1 - x0, h = y1 - y0;
        if (w < 2 || h < 2)
        {
            return;
        }

        var horizontal = h > w || (h == w && rnd.Next(2) == 0);
        if (horizontal)
        {
            var wy = y0 + 1 + (2 * rnd.Next(h / 2));
            var gap = x0 + (2 * rnd.Next((w / 2) + 1));
            for (var x = x0; x <= x1; x++)
            {
                if (x != gap)
                {
                    Set(grid, recorder, grid.Index(x, wy), Cell.Wall);
                }
            }

            Divide(grid, rnd, recorder, x0, y0, x1, wy - 1);
            Divide(grid, rnd, recorder, x0, wy + 1, x1, y1);
        }
        else
        {
            var wx = x0 + 1 + (2 * rnd.Next(w / 2));
            var gap = y0 + (2 * rnd.Next((h / 2) + 1));
            for (var y = y0; y <= y1; y++)
            {
                if (y != gap)
                {
                    Set(grid, recorder, grid.Index(wx, y), Cell.Wall);
                }
            }

            Divide(grid, rnd, recorder, x0, y0, wx - 1, y1);
            Divide(grid, rnd, recorder, wx + 1, y0, x1, y1);
        }
    }
}

public sealed class ScatteredWalls : MazeGenerator
{
    public override string Id => "scatter";
    public override string Name => "Random walls";

    protected override void Build(Grid grid, Random rnd, GridRecorder recorder)
    {
        ClearAll(grid, recorder);
        foreach (var cell in MazeMath.ShuffledCells(grid, rnd))
        {
            if (rnd.NextDouble() < 0.3)
            {
                Set(grid, recorder, cell, Cell.Wall);
            }
        }
    }
}

/// <summary>Patches of mud plus a few walls: the layout where Dijkstra and A* beat BFS on cost.</summary>
public sealed class MudTerrain : MazeGenerator
{
    public override string Id => "mud";
    public override string Name => "Mud terrain";

    protected override void Build(Grid grid, Random rnd, GridRecorder recorder)
    {
        ClearAll(grid, recorder);
        var noise = MazeMath.SmoothNoise(grid, rnd);
        foreach (var cell in MazeMath.ShuffledCells(grid, rnd))
        {
            if (noise[cell] > 0.62)
            {
                Set(grid, recorder, cell, Cell.Mud);
            }
            else if (rnd.NextDouble() < 0.06)
            {
                Set(grid, recorder, cell, Cell.Wall);
            }
        }
    }
}

internal static class MazeMath
{
    public static IEnumerable<int> CellsTwoAway(Grid grid, int cell)
    {
        int x = grid.X(cell), y = grid.Y(cell);
        if (y - 2 >= 1)
        {
            yield return grid.Index(x, y - 2);
        }

        if (x + 2 <= grid.Width - 2)
        {
            yield return grid.Index(x + 2, y);
        }

        if (y + 2 <= grid.Height - 2)
        {
            yield return grid.Index(x, y + 2);
        }

        if (x - 2 >= 1)
        {
            yield return grid.Index(x - 2, y);
        }
    }

    public static int Between(Grid grid, int a, int b) =>
        grid.Index((grid.X(a) + grid.X(b)) / 2, (grid.Y(a) + grid.Y(b)) / 2);

    public static int[] ShuffledCells(Grid grid, Random rnd)
    {
        var cells = Enumerable.Range(0, grid.Count).ToArray();
        rnd.Shuffle(cells);
        return cells;
    }

    /// <summary>Value noise in 0..1 from a coarse random lattice, bilinearly interpolated.</summary>
    public static double[] SmoothNoise(Grid grid, Random rnd)
    {
        const int Step = 6;
        int lw = (grid.Width / Step) + 2, lh = (grid.Height / Step) + 2;
        var lattice = new double[lw * lh];
        for (var i = 0; i < lattice.Length; i++)
        {
            lattice[i] = rnd.NextDouble();
        }

        var result = new double[grid.Count];
        for (var y = 0; y < grid.Height; y++)
        {
            for (var x = 0; x < grid.Width; x++)
            {
                double fx = (double)x / Step, fy = (double)y / Step;
                int ix = (int)fx, iy = (int)fy;
                double tx = Fade(fx - ix), ty = Fade(fy - iy);
                double a = lattice[(iy * lw) + ix], b = lattice[(iy * lw) + ix + 1];
                double c = lattice[((iy + 1) * lw) + ix], d = lattice[((iy + 1) * lw) + ix + 1];
                result[grid.Index(x, y)] = Lerp(Lerp(a, b, tx), Lerp(c, d, tx), ty);
            }
        }

        return result;
    }

    private static double Fade(double t) => t * t * (3 - (2 * t));

    private static double Lerp(double a, double b, double t) => a + ((b - a) * t);
}

public static class MazeCatalog
{
    public static IReadOnlyList<MazeGenerator> All { get; } =
    [
        new RecursiveBacktracker(),
        new RandomizedPrim(),
        new RecursiveDivision(),
        new MudTerrain(),
        new ScatteredWalls(),
    ];

    public static MazeGenerator? Find(string id) =>
        All.FirstOrDefault(g => string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase));
}
