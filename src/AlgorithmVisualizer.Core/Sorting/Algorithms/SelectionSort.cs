namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class SelectionSort : ISortAlgorithm
{
    public string Id => "selection";
    public string Name => "Selection Sort";
    public string AverageTime => "O(n²)";
    public string ExtraSpace => "O(1)";
    public bool Stable => false;
    public string Idea => "Scans the rest for the minimum and swaps it in. Few writes, always n²/2 comparisons.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        for (var i = 0; i < array.Length - 1; i++)
        {
            var min = i;
            for (var j = i + 1; j < array.Length; j++)
            {
                if (array.Less(j, min))
                {
                    min = j;
                }
            }

            array.Swap(i, min);
        }
    }
}
