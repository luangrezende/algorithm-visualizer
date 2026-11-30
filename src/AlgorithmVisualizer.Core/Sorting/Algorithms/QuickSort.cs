namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class QuickSort : ISortAlgorithm
{
    public string Id => "quick";
    public string Name => "Quick Sort";
    public string AverageTime => "O(n log n)";
    public string ExtraSpace => "O(log n)";
    public bool Stable => false;
    public string Idea => "Picks a pivot (median of three), splits smaller values left and larger right, recurses.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        Sort(array, 0, array.Length - 1);
    }

    private static void Sort(TracedArray array, int lo, int hi)
    {
        while (lo < hi)
        {
            var p = Partition(array, lo, hi);

            // Recurse into the smaller side and loop over the larger one to keep the stack at O(log n).
            if (p - lo < hi - p)
            {
                Sort(array, lo, p - 1);
                lo = p + 1;
            }
            else
            {
                Sort(array, p + 1, hi);
                hi = p - 1;
            }
        }
    }

    private static int Partition(TracedArray array, int lo, int hi)
    {
        var mid = lo + ((hi - lo) / 2);
        if (array.Less(mid, lo))
        {
            array.Swap(mid, lo);
        }

        if (array.Less(hi, lo))
        {
            array.Swap(hi, lo);
        }

        if (array.Less(mid, hi))
        {
            array.Swap(mid, hi);
        }

        var store = lo;
        for (var j = lo; j < hi; j++)
        {
            if (array.Less(j, hi))
            {
                array.Swap(store, j);
                store++;
            }
        }

        array.Swap(store, hi);
        return store;
    }
}
