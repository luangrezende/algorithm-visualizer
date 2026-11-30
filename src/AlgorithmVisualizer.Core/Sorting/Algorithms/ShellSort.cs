namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

public sealed class ShellSort : ISortAlgorithm
{
    private static readonly int[] CiuraGaps = [701, 301, 132, 57, 23, 10, 4, 1];

    public string Id => "shell";
    public string Name => "Shell Sort";
    public string AverageTime => "≈ O(n^1.3)";
    public string ExtraSpace => "O(1)";
    public bool Stable => false;
    public string Idea => "Insertion sort over shrinking gaps (Ciura's sequence): far moves first, fine tuning last.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        foreach (var gap in Gaps(array.Length))
        {
            for (var i = gap; i < array.Length; i++)
            {
                for (var j = i; j >= gap && array.Less(j, j - gap); j -= gap)
                {
                    array.Swap(j, j - gap);
                }
            }
        }
    }

    private static IEnumerable<int> Gaps(int length)
    {
        var extra = new List<int>();
        for (var g = (int)(CiuraGaps[0] * 2.25); g < length; g = (int)(g * 2.25))
        {
            extra.Add(g);
        }

        extra.Reverse();
        return extra.Concat(CiuraGaps).Where(g => g < length);
    }
}
