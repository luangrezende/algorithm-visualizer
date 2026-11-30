namespace AlgorithmVisualizer.Core.Sorting;

public interface ISortAlgorithm
{
    /// <summary>Short stable key, used in URLs and the UI.</summary>
    string Id { get; }

    string Name { get; }

    string AverageTime { get; }

    string ExtraSpace { get; }

    bool Stable { get; }

    /// <summary>One sentence on how it works, shown under the lane.</summary>
    string Idea { get; }

    void Sort(TracedArray array);
}

public static class SortExtensions
{
    public static SortTrace Run(this ISortAlgorithm algorithm, int[] input)
    {
        ArgumentNullException.ThrowIfNull(algorithm);
        ArgumentNullException.ThrowIfNull(input);
        var array = new TracedArray(input);
        algorithm.Sort(array);
        return array.ToTrace((int[])input.Clone());
    }
}
