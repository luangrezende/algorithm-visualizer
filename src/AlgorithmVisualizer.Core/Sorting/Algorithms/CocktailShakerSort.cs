namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class CocktailShakerSort : ISortAlgorithm
{
    public string Id => "cocktail";
    public string Name => "Cocktail Shaker";
    public string AverageTime => "O(n²)";
    public string ExtraSpace => "O(1)";
    public bool Stable => true;
    public string Idea => "Bubble sort in both directions, so small values near the end move back quickly.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        int start = 0, end = array.Length - 1;
        var swapped = true;
        while (swapped && start < end)
        {
            swapped = false;
            for (var i = start; i < end; i++)
            {
                if (array.Less(i + 1, i))
                {
                    array.Swap(i, i + 1);
                    swapped = true;
                }
            }

            end--;
            for (var i = end; i > start; i--)
            {
                if (array.Less(i, i - 1))
                {
                    array.Swap(i, i - 1);
                    swapped = true;
                }
            }

            start++;
        }
    }
}
