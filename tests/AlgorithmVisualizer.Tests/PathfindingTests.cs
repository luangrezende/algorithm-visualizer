using AlgorithmVisualizer.Core.Pathfinding;

namespace AlgorithmVisualizer.Tests;

public class PathfindingTests
{
    private const int W = 41;
    private const int H = 21;

    public static TheoryData<string, int> MazeSeeds()
    {
        var data = new TheoryData<string, int>();
        foreach (var generator in MazeCatalog.All)
        {
            foreach (var seed in new[] { 1, 2, 3 })
            {
                data.Add(generator.Id, seed);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(MazeSeeds))]
    public void Optimal_algorithms_agree_on_the_cost_and_paths_are_valid(string generatorId, int seed)
    {
        var grid = MazeCatalog.Find(generatorId)!.Generate(new Grid(W, H), seed).Grid;
        var results = PathfinderCatalog.All.Select(p => (p, r: p.Search(grid))).ToList();

        var optimalCosts = results.Where(x => x.p.Optimal).Select(x => x.r.PathCost).Distinct().ToList();
        Assert.Single(optimalCosts);

        var bfs = results.Single(x => x.p.Id == "bfs").r;
        foreach (var (pathfinder, result) in results)
        {
            Assert.Equal(bfs.Found, result.Found);
            if (!result.Found)
            {
                continue;
            }

            Assert.True(result.PathCost >= optimalCosts[0], $"{pathfinder.Id} beat the optimum");
            Assert.True(result.PathCells >= bfs.PathCells, $"{pathfinder.Id} found fewer cells than BFS");
            AssertPathIsWalkable(grid, PathOf(result));
        }
    }

    [Theory]
    [InlineData("backtracker")]
    [InlineData("prim")]
    [InlineData("division")]
    public void Mazes_connect_start_and_target(string generatorId)
    {
        for (var seed = 0; seed < 10; seed++)
        {
            var grid = MazeCatalog.Find(generatorId)!.Generate(new Grid(W, H), seed).Grid;
            Assert.True(new BreadthFirstSearch().Search(grid).Found, $"seed {seed}");
        }
    }

    [Fact]
    public void Perfect_mazes_have_one_corridor_cell_between_each_pair_of_rooms()
    {
        var grid = new RecursiveBacktracker().Generate(new Grid(W, H), 5).Grid;
        var rooms = 0;
        var openings = 0;
        for (var y = 1; y < H - 1; y++)
        {
            for (var x = 1; x < W - 1; x++)
            {
                var empty = grid.Cells[grid.Index(x, y)] == Cell.Empty;
                if (x % 2 == 1 && y % 2 == 1)
                {
                    Assert.True(empty);
                    rooms++;
                }
                else if ((x % 2) != (y % 2) && empty)
                {
                    openings++;
                }
            }
        }

        // A spanning tree over the rooms has exactly rooms - 1 edges.
        Assert.Equal(rooms - 1, openings);
    }

    [Fact]
    public void Maze_trace_replays_to_the_final_grid()
    {
        var start = new Grid(W, H);
        foreach (var generator in MazeCatalog.All)
        {
            var maze = generator.Generate(start, 9);
            var cells = new Cell[start.Count];
            for (var i = 0; i < maze.Steps.Length; i += 2)
            {
                switch ((GridOp)maze.Steps[i])
                {
                    case GridOp.FillWalls:
                        Array.Fill(cells, Cell.Wall);
                        break;
                    case GridOp.Wall:
                        cells[maze.Steps[i + 1]] = Cell.Wall;
                        break;
                    case GridOp.Mud:
                        cells[maze.Steps[i + 1]] = Cell.Mud;
                        break;
                    case GridOp.Clear:
                        cells[maze.Steps[i + 1]] = Cell.Empty;
                        break;
                }
            }

            Assert.Equal(maze.Grid.Cells, cells);
        }
    }

    [Fact]
    public void Dijkstra_goes_around_mud_while_bfs_walks_through_it()
    {
        // A straight corridor of mud with a free detour above it.
        var grid = new Grid(9, 5, start: 0, target: 8);
        for (var x = 1; x < 8; x++)
        {
            grid.Cells[grid.Index(x, 0)] = Cell.Mud;
        }

        var bfs = new BreadthFirstSearch().Search(grid);
        var dijkstra = new Dijkstra().Search(grid);

        Assert.Equal(9, bfs.PathCells);
        Assert.True(dijkstra.PathCost < bfs.PathCost);
    }

    [Fact]
    public void Path_cost_counts_every_cell_entered_but_not_the_start()
    {
        // grid.js repeats this rule to label each panel, so the label matches the results table.
        var grid = new Grid(9, 5, start: 0, target: 8);
        grid.Cells[0] = Cell.Mud;
        for (var x = 1; x < 8; x++)
        {
            grid.Cells[grid.Index(x, 0)] = Cell.Mud;
        }

        var bfs = new BreadthFirstSearch().Search(grid);
        var dijkstra = new Dijkstra().Search(grid);

        Assert.Equal((7 * Grid.MudCost) + 1, bfs.PathCost);
        Assert.Equal(11, dijkstra.PathCells);
        Assert.Equal(10, dijkstra.PathCost);
    }

    [Fact]
    public void Walled_off_target_is_reported_as_not_found()
    {
        var grid = new Grid(7, 7, start: 0, target: 24);
        foreach (var n in new[] { 17, 23, 25, 31 })
        {
            grid.Cells[n] = Cell.Wall;
        }

        foreach (var pathfinder in PathfinderCatalog.All)
        {
            var result = pathfinder.Search(grid);
            Assert.False(result.Found);
            Assert.Equal(0, result.PathCells);
        }
    }

    private static List<int> PathOf(SearchResult result)
    {
        var path = new List<int>();
        for (var i = 0; i < result.Steps.Length; i += 2)
        {
            if ((GridOp)result.Steps[i] == GridOp.Path)
            {
                path.Add(result.Steps[i + 1]);
            }
        }

        return path;
    }

    private static void AssertPathIsWalkable(Grid grid, List<int> path)
    {
        Assert.Equal(grid.Start, path[0]);
        Assert.Equal(grid.Target, path[^1]);
        for (var i = 1; i < path.Count; i++)
        {
            Assert.True(grid.IsWalkable(path[i]));
            Assert.Equal(1, grid.Manhattan(path[i - 1], path[i]));
        }
    }
}
