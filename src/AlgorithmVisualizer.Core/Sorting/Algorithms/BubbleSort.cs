namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class BubbleSort : ISortAlgorithm
{
    public string Id => "bubble";
    public string Name => "Bubble Sort";
    public string AverageTime => "O(n²)";
    public string ExtraSpace => "O(1)";
    public bool Stable => true;
    public string Idea => "Swaps neighbours until the largest value bubbles to the end, pass after pass.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        for (var end = array.Length - 1; end > 0; end--)
        {
            var swapped = false;
            for (var i = 0; i < end; i++)
            {
                if (array.Less(i + 1, i))
                {
                    array.Swap(i, i + 1);
                    swapped = true;
                }
            }

            if (!swapped)
            {
                return;
            }
        }
    }
}
