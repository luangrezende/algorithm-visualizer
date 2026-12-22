# Algorithm Visualizer

Race sorting algorithms on the same input and watch different searches find a route through the same maze. Each animation replays the operations the algorithm performed.

[Try it in your browser](https://luangrezende.github.io/algorithm-visualizer/) · [Watch the demo](https://youtu.be/NqOF6sP0tV0) · [Algorithm reference](docs/algorithms.md)

<p align="center">
  <img src="docs/images/comparison.gif" width="600" alt="Six sorts rearrange bars, four searches explore a maze and four more sorts arrange color wheels">
</p>

## What it does

- Compare 10 sorting algorithms using bars, dots or color wheels. Switch between random, reversed, nearly sorted and repeated values.
- Draw walls and mud, move the endpoints or generate a maze. Compare A*, Dijkstra, breadth-first, depth-first and greedy best-first search.
- Pause a run to inspect the counters. On the sorting page, press **→** to advance one step.

## Quick start

Open the [live demo](https://luangrezende.github.io/algorithm-visualizer/). Press **Space** to start or pause, **N** for a new layout and **F** to hide the controls.

To run locally, install the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Git.

```bash
git clone https://github.com/luangrezende/algorithm-visualizer.git
cd algorithm-visualizer
dotnet run --project src/AlgorithmVisualizer.Web --launch-profile http
```

Open [localhost:5269](http://localhost:5269). On Windows, `run.cmd` builds the app and opens the browser.

## How it works

The C# algorithms record comparisons, swaps, writes and grid visits. The browser replays the recording at the same pace for every lane. A shorter race means fewer recorded steps. To compare actual CPU speed, you would need a separate benchmark.

Try drawing a strip of mud across a direct route. A muddy cell costs five times as much as a regular cell. Breadth-first search minimizes steps, while Dijkstra and A* minimize total cost. Compare the route each one chooses.

## Development

```bash
dotnet test AlgorithmVisualizer.slnx
dotnet format AlgorithmVisualizer.slnx --verify-no-changes
```

The [reference](docs/algorithms.md) covers the operation format, complexity tables, [adding an algorithm](docs/algorithms.md#add-a-sorting-algorithm) and deployment.

## License

[MIT](LICENSE) © Luan Rezende
