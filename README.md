# Algorithm Visualizer

[![CI](https://github.com/luangrezende/algorithm-visualizer/actions/workflows/ci.yml/badge.svg)](https://github.com/luangrezende/algorithm-visualizer/actions/workflows/ci.yml)
[![Deploy](https://github.com/luangrezende/algorithm-visualizer/actions/workflows/pages.yml/badge.svg)](https://github.com/luangrezende/algorithm-visualizer/actions/workflows/pages.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Blazor WebAssembly](https://img.shields.io/badge/Blazor-WebAssembly-512BD4?logo=blazor)
![License: MIT](https://img.shields.io/badge/License-MIT-green)

Sorting and pathfinding algorithms written in C# and run in your browser with Blazor WebAssembly.
Watch them race, hear them sort, and draw walls to see how each search reacts.

**[Open the live demo →](https://luangrezende.github.io/algorithm-visualizer/)**

[Watch the 3-minute video](https://youtu.be/NqOF6sP0tV0) ·
[Read the article (Portuguese)](https://medium.com/@luangrezende/4ad9bfc81f17)

![Sorting race](docs/sorting-race.gif)

## What you can do

**Sorting race**
- Race up to 10 algorithms on the same array. Every lane advances the same number of steps per
  second, so the first one to finish really did the least work.
- Choose the input: random, nearly sorted, reversed or few unique values, with 16 to 400 items.
- Switch between bars, dots and a circle view.
- Turn on sound: each value plays a pitch as it is touched, the "sound of sorting".
- See comparisons and writes for each lane, plus a results table with medals when the race ends.

**Pathfinding**

![Pathfinding](docs/pathfinding.gif)

- Run A\*, Dijkstra, Breadth-First Search, Greedy Best-First or Depth-First Search, alone or
  side by side on the same grid.
- Generate a maze (recursive backtracker, Prim, recursive division), scattered walls or mud terrain.
- Draw walls and mud with the mouse, and drag the start and target cells.
- Mud costs 5 to cross. This shows why BFS gives the shortest path in steps but not the cheapest,
  while Dijkstra and A\* always give the cheapest.

**Both pages**
- Keyboard: `Space` start or pause, `R` reset, `N` new array or new maze, `F` focus mode
  (hides the controls so you can record the screen, `Esc` leaves). On the sorting page, `→` runs
  one step and `S` toggles sound.

## How it works

The algorithms do not draw anything. Each one runs once, in C#, against an instrumented data
structure that records every operation into a compact **trace**:

| Page | Trace entry | Operations |
| --- | --- | --- |
| Sorting | `(op, a, b)` as three `int`s | compare, swap, write |
| Pathfinding | `(op, cell)` as two `int`s | open, close, path, wall, clear, mud |

The trace goes to JavaScript as a single byte array. A canvas renderer replays it at the
speed you pick, with `requestAnimationFrame`. This design has three benefits:

- **Honest counters.** Comparisons and writes are counted by the C# code, not estimated by the
  animation.
- **Fair races.** Every lane replays its trace at the same rate, so the visual order of finishers
  matches the real amount of work.
- **Testable.** The tests replay each trace and check that it produces the same sorted array or
  grid as the algorithm.

```
AlgorithmVisualizer.Core  (plain .NET library, no UI)
├── Sorting/       TracedArray, SortTrace, 10 algorithms, input generator
└── Pathfinding/   Grid, GridRecorder, 5 pathfinders, 5 maze generators

AlgorithmVisualizer.Web   (Blazor WebAssembly)
├── Pages/         Sorting.razor, Pathfinding.razor: controls, results, explanations
└── wwwroot/js/    sorting.js, grid.js: canvas replay; audio.js: WebAudio tones

AlgorithmVisualizer.Tests (xUnit)
```

## Algorithms

### Sorting

| Algorithm | Average time | Extra space | Stable |
| --- | --- | --- | --- |
| Bubble Sort | O(n²) | O(1) | yes |
| Cocktail Shaker | O(n²) | O(1) | yes |
| Insertion Sort | O(n²) | O(1) | yes |
| Selection Sort | O(n²) | O(1) | no |
| Shell Sort | ≈ O(n^1.3) | O(1) | no |
| Comb Sort | ≈ O(n² / 2^p) | O(1) | no |
| Merge Sort | O(n log n) | O(n) | yes |
| Quick Sort | O(n log n) | O(log n) | no |
| Heap Sort | O(n log n) | O(1) | no |
| Radix Sort (LSD) | O(d·n) | O(n + b) | yes |

### Pathfinding

| Algorithm | Cheapest path guaranteed | Idea |
| --- | --- | --- |
| A\* | yes | Dijkstra guided by the Manhattan distance to the target |
| Dijkstra | yes | Expands the cheapest known cell first |
| Breadth-First Search | only without mud | Expands in rings, counting steps |
| Greedy Best-First | no | Runs toward the target, ignoring the cost so far |
| Depth-First Search | no | Follows one corridor until it hits a dead end |

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
# Windows: build and open http://localhost:5269
run.cmd

# Any OS
dotnet run --project src/AlgorithmVisualizer.Web --launch-profile http

# Tests and format check
dotnet test AlgorithmVisualizer.slnx
dotnet format AlgorithmVisualizer.slnx --verify-no-changes
```

Every push to `main` runs the tests, publishes the app and deploys it to GitHub Pages
([`pages.yml`](.github/workflows/pages.yml)).

The [`Dockerfile`](Dockerfile) builds the same static site and serves it with nginx on `$PORT`
(8080 by default), for hosts such as Railway:

```bash
docker build -t algorithm-visualizer .
docker run --rm -p 8080:8080 algorithm-visualizer
```

## Add a sorting algorithm

1. Create a class in `src/AlgorithmVisualizer.Core/Sorting/Algorithms` that implements
   `ISortAlgorithm`. Do every read and write through the `TracedArray` you receive:
   `Compare`, `Less`, `Swap` and `Write` record the steps.
2. Add it to `SortCatalog.All`.
3. Run the tests. The shared theory sorts every input shape with your algorithm and checks the replay.

Pathfinders work the same way: inherit `Pathfinder` (or `BestFirstPathfinder` for a priority-queue
search) and register it in `PathfinderCatalog.All`.

## License

[MIT](LICENSE) © Luan Rezende
