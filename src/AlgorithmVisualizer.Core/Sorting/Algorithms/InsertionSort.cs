namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class InsertionSort : ISortAlgorithm
{
    public string Id => "insertion";
    public string Name => "Insertion Sort";
    public string AverageTime => "O(n²)";
    public string ExtraSpace => "O(1)";
    public bool Stable => true;
    public string Idea => "Grows a sorted prefix, sliding each new value left into place. Fast on nearly sorted data.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        for (var i = 1; i < array.Length; i++)
        {
            for (var j = i; j > 0 && array.Less(j, j - 1); j--)
            {
                array.Swap(j, j - 1);
            }
        }
    }
}
