namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class HeapSort : ISortAlgorithm
{
    public string Id => "heap";
    public string Name => "Heap Sort";
    public string AverageTime => "O(n log n)";
    public string ExtraSpace => "O(1)";
    public bool Stable => false;
    public string Idea => "Builds a max-heap in place, then moves the root to the end and repairs the heap.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        var n = array.Length;
        for (var i = (n / 2) - 1; i >= 0; i--)
        {
            SiftDown(array, i, n);
        }

        for (var end = n - 1; end > 0; end--)
        {
            array.Swap(0, end);
            SiftDown(array, 0, end);
        }
    }

    private static void SiftDown(TracedArray array, int root, int size)
    {
        while (true)
        {
            var largest = root;
            var left = (2 * root) + 1;
            var right = left + 1;
            if (left < size && array.Less(largest, left))
            {
                largest = left;
            }

            if (right < size && array.Less(largest, right))
            {
                largest = right;
            }

            if (largest == root)
            {
                return;
            }

            array.Swap(root, largest);
            root = largest;
        }
    }
}
