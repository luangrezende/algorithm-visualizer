namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class CombSort : ISortAlgorithm
{
    public string Id => "comb";
    public string Name => "Comb Sort";
    public string AverageTime => "≈ O(n² / 2^p)";
    public string ExtraSpace => "O(1)";
    public bool Stable => false;
    public string Idea => "Bubble sort with a gap that shrinks by 1.3 each pass, killing the slow 'turtles'.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        var gap = array.Length;
        var sorted = false;
        while (!sorted)
        {
            gap = Math.Max(1, (int)(gap / 1.3));
            sorted = gap == 1;
            for (var i = 0; i + gap < array.Length; i++)
            {
                if (array.Less(i + gap, i))
                {
                    array.Swap(i, i + gap);
                    sorted = false;
                }
            }
        }
    }
}
