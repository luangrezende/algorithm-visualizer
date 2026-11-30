using AlgorithmVisualizer.Core.Sorting.Algorithms;

namespace AlgorithmVisualizer.Core.Sorting;

public static class SortCatalog
{
    public static IReadOnlyList<ISortAlgorithm> All { get; } =
    [
        new BubbleSort(),
        new CocktailShakerSort(),
        new InsertionSort(),
        new SelectionSort(),
        new ShellSort(),
        new CombSort(),
        new MergeSort(),
        new QuickSort(),
        new HeapSort(),
        new RadixSort(),
    ];

    public static ISortAlgorithm? Find(string id) =>
        All.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));
}

public enum InputShape
{
    Random,
    NearlySorted,
    Reversed,
    FewUnique,
}

public static class InputFactory
{
    /// <summary>Values 1..size in the requested shape. The same seed always gives the same array.</summary>
    public static int[] Create(int size, InputShape shape, int seed)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 2);
        var rnd = new Random(seed);
        var a = Enumerable.Range(1, size).ToArray();
        switch (shape)
        {
            case InputShape.Random:
                Shuffle(a, rnd);
                break;
            case InputShape.NearlySorted:
                for (var k = 0; k < Math.Max(1, size / 20); k++)
                {
                    var i = rnd.Next(size);
                    var j = Math.Clamp(i + rnd.Next(-4, 5), 0, size - 1);
                    (a[i], a[j]) = (a[j], a[i]);
                }

                break;
            case InputShape.Reversed:
                Array.Reverse(a);
                break;
            case InputShape.FewUnique:
                var levels = 5;
                for (var i = 0; i < size; i++)
                {
                    a[i] = (((i * levels / size) + 1) * size) / levels;
                }

                Shuffle(a, rnd);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(shape), shape, null);
        }

        return a;
    }

    private static void Shuffle(int[] a, Random rnd)
    {
        for (var i = a.Length - 1; i > 0; i--)
        {
            var j = rnd.Next(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
    }
}
