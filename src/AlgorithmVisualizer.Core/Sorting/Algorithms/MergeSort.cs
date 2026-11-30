namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class MergeSort : ISortAlgorithm
{
    public string Id => "merge";
    public string Name => "Merge Sort";
    public string AverageTime => "O(n log n)";
    public string ExtraSpace => "O(n)";
    public bool Stable => true;
    public string Idea => "Sorts each half, then merges the two sorted halves through a buffer.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        var buffer = new int[array.Length];
        Sort(array, buffer, 0, array.Length - 1);
    }

    private static void Sort(TracedArray array, int[] buffer, int lo, int hi)
    {
        if (lo >= hi)
        {
            return;
        }

        var mid = lo + ((hi - lo) / 2);
        Sort(array, buffer, lo, mid);
        Sort(array, buffer, mid + 1, hi);
        Merge(array, buffer, lo, mid, hi);
    }

    private static void Merge(TracedArray array, int[] buffer, int lo, int mid, int hi)
    {
        for (var k = lo; k <= hi; k++)
        {
            buffer[k] = array[k];
        }

        int i = lo, j = mid + 1;
        for (var k = lo; k <= hi; k++)
        {
            if (i > mid)
            {
                array.Write(k, buffer[j++]);
            }
            else if (j > hi)
            {
                array.Write(k, buffer[i++]);
            }
            else if (array.CompareValues(buffer[j], buffer[i], j, i) < 0)
            {
                array.Write(k, buffer[j++]);
            }
            else
            {
                array.Write(k, buffer[i++]);
            }
        }
    }
}
