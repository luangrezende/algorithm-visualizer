namespace AlgorithmVisualizer.Core.Pathfinding;

public abstract class Pathfinder
{
    public abstract string Id { get; }

    public abstract string Name { get; }

    /// <summary>One sentence on how it explores, shown in the UI.</summary>
    public abstract string Idea { get; }

    /// <summary>Whether the path it returns is always the cheapest one, counting mud.</summary>
    public abstract bool Optimal { get; }

    public SearchResult Search(Grid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var parent = new int[grid.Count];
        Array.Fill(parent, -1);
        var recorder = new GridRecorder();
        var (found, visited) = Explore(grid, parent, recorder);

        int cells = 0, cost = 0;
        if (found)
        {
            var path = new List<int>();
            for (var c = grid.Target; c != grid.Start; c = parent[c])
            {
                path.Add(c);
                cost += grid.CostToEnter(c);
            }

            path.Add(grid.Start);
            path.Reverse();
            foreach (var c in path)
            {
                recorder.Add(GridOp.Path, c);
            }

            cells = path.Count;
        }

        return new SearchResult(Id, recorder.ToArray(), found, visited, cells, cost);
    }

    /// <summary>Explores the grid, filling <paramref name="parent"/> so the path can be walked back from the target.</summary>
    protected abstract (bool Found, int Visited) Explore(Grid grid, int[] parent, GridRecorder recorder);
}

public sealed class BreadthFirstSearch : Pathfinder
{
    public override string Id => "bfs";
    public override string Name => "Breadth-First Search";
    public override string Idea => "Expands in rings of equal distance. Fewest cells, but blind to the cost of mud.";
    public override bool Optimal => false;

    protected override (bool, int) Explore(Grid grid, int[] parent, GridRecorder recorder)
    {
        var seen = new bool[grid.Count];
        var queue = new Queue<int>();
        queue.Enqueue(grid.Start);
        seen[grid.Start] = true;
        recorder.Add(GridOp.Open, grid.Start);
        var visited = 0;
        while (queue.TryDequeue(out var cell))
        {
            recorder.Add(GridOp.Close, cell);
            visited++;
            if (cell == grid.Target)
            {
                return (true, visited);
            }

            foreach (var n in grid.Neighbors(cell))
            {
                if (!seen[n])
                {
                    seen[n] = true;
                    parent[n] = cell;
                    queue.Enqueue(n);
                    recorder.Add(GridOp.Open, n);
                }
            }
        }

        return (false, visited);
    }
}

public sealed class DepthFirstSearch : Pathfinder
{
    public override string Id => "dfs";
    public override string Name => "Depth-First Search";
    public override string Idea => "Runs down one corridor until it hits a dead end, then backtracks. Finds a path, rarely a good one.";
    public override bool Optimal => false;

    protected override (bool, int) Explore(Grid grid, int[] parent, GridRecorder recorder)
    {
        var closed = new bool[grid.Count];
        var stack = new Stack<(int Cell, int From)>();
        stack.Push((grid.Start, -1));
        recorder.Add(GridOp.Open, grid.Start);
        var visited = 0;
        while (stack.TryPop(out var item))
        {
            if (closed[item.Cell])
            {
                continue;
            }

            closed[item.Cell] = true;
            parent[item.Cell] = item.From;
            recorder.Add(GridOp.Close, item.Cell);
            visited++;
            if (item.Cell == grid.Target)
            {
                return (true, visited);
            }

            foreach (var n in grid.Neighbors(item.Cell).Reverse())
            {
                if (!closed[n])
                {
                    stack.Push((n, item.Cell));
                    recorder.Add(GridOp.Open, n);
                }
            }
        }

        return (false, visited);
    }
}

/// <summary>Shared priority-queue search: Dijkstra, A* and greedy best-first differ only in the priority.</summary>
public abstract class BestFirstPathfinder : Pathfinder
{
    protected override (bool, int) Explore(Grid grid, int[] parent, GridRecorder recorder)
    {
        var cost = new int[grid.Count];
        Array.Fill(cost, int.MaxValue);
        var closed = new bool[grid.Count];
        var open = new PriorityQueue<int, (int Priority, int Heuristic, long Order)>();
        long order = 0;

        cost[grid.Start] = 0;
        open.Enqueue(grid.Start, (Priority(0, Heuristic(grid, grid.Start)), Heuristic(grid, grid.Start), order++));
        recorder.Add(GridOp.Open, grid.Start);
        var visited = 0;
        while (open.TryDequeue(out var cell, out _))
        {
            if (closed[cell])
            {
                continue;
            }

            closed[cell] = true;
            recorder.Add(GridOp.Close, cell);
            visited++;
            if (cell == grid.Target)
            {
                return (true, visited);
            }

            foreach (var n in grid.Neighbors(cell))
            {
                var newCost = cost[cell] + grid.CostToEnter(n);
                if (closed[n] || newCost >= cost[n])
                {
                    continue;
                }

                cost[n] = newCost;
                parent[n] = cell;
                var h = Heuristic(grid, n);
                open.Enqueue(n, (Priority(newCost, h), h, order++));
                recorder.Add(GridOp.Open, n);
            }
        }

        return (false, visited);
    }

    protected abstract int Priority(int costSoFar, int heuristic);

    private static int Heuristic(Grid grid, int cell) => grid.Manhattan(cell, grid.Target);
}

public sealed class Dijkstra : BestFirstPathfinder
{
    public override string Id => "dijkstra";
    public override string Name => "Dijkstra";
    public override string Idea => "Always expands the cheapest cell so far. Cheapest path guaranteed, but searches in every direction.";
    public override bool Optimal => true;

    protected override int Priority(int costSoFar, int heuristic) => costSoFar;
}

public sealed class AStar : BestFirstPathfinder
{
    public override string Id => "astar";
    public override string Name => "A*";
    public override string Idea => "Dijkstra plus a Manhattan-distance guess to the goal. Still optimal, far fewer cells.";
    public override bool Optimal => true;

    protected override int Priority(int costSoFar, int heuristic) => costSoFar + heuristic;
}

public sealed class GreedyBestFirst : BestFirstPathfinder
{
    public override string Id => "greedy";
    public override string Name => "Greedy Best-First";
    public override string Idea => "Only looks at the distance to the goal. Very fast in open space, easily fooled by walls.";
    public override bool Optimal => false;

    protected override int Priority(int costSoFar, int heuristic) => heuristic;
}

public static class PathfinderCatalog
{
    public static IReadOnlyList<Pathfinder> All { get; } =
    [
        new AStar(),
        new Dijkstra(),
        new BreadthFirstSearch(),
        new GreedyBestFirst(),
        new DepthFirstSearch(),
    ];

    public static Pathfinder? Find(string id) =>
        All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
}
