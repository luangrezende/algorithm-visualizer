# Algorithm reference

[Back to the project](../README.md) · [Sorting replay](sorting-race.gif) · [Maze replay](pathfinding.gif)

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

## Add a sorting algorithm

1. Create a class in `src/AlgorithmVisualizer.Core/Sorting/Algorithms` that implements
   `ISortAlgorithm`. Do every read and write through the `TracedArray` you receive:
   `Compare`, `Less`, `Swap` and `Write` record the steps.
2. Add it to `SortCatalog.All`.
3. Run the tests. The shared theory sorts every input shape with your algorithm and checks the replay.

Pathfinders work the same way: inherit `Pathfinder` (or `BestFirstPathfinder` for a priority-queue
search) and register it in `PathfinderCatalog.All`.

## Deployment

Every push to `main` runs the tests, publishes the app and deploys it to GitHub Pages
([`pages.yml`](../.github/workflows/pages.yml)).

The [`Dockerfile`](../Dockerfile) builds the same static site and serves it with nginx on `$PORT`
(8080 by default), for hosts such as Railway:

```bash
docker build -t algorithm-visualizer .
docker run --rm -p 8080:8080 algorithm-visualizer
```
