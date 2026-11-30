namespace AlgorithmVisualizer.Core.Sorting.Algorithms;

/// <summary>LSD radix sort, base 10. Works on non-negative values, which is what the generator produces.</summary>
public sealed class RadixSort : ISortAlgorithm
{
    private const int Base = 10;

    public string Id => "radix";
    public string Name => "Radix Sort (LSD)";
    public string AverageTime => "O(d·n)";
    public string ExtraSpace => "O(n + b)";
    public bool Stable => true;
    public string Idea => "Never compares two values: distributes by last digit, then tens, then hundreds.";

    public void Sort(TracedArray array)
    {
        ArgumentNullException.ThrowIfNull(array);
        var n = array.Length;
        if (n == 0)
        {
            return;
        }

        var max = 0;
        for (var i = 0; i < n; i++)
        {
            if (array[i] < 0)
            {
                throw new ArgumentException("Radix sort here only handles non-negative values.", nameof(array));
            }

            max = Math.Max(max, array[i]);
        }

        var output = new int[n];
        for (var exp = 1; max / exp > 0; exp *= Base)
        {
            var count = new int[Base];
            for (var i = 0; i < n; i++)
            {
                count[array[i] / exp % Base]++;
            }

            for (var d = 1; d < Base; d++)
            {
                count[d] += count[d - 1];
            }

            for (var i = n - 1; i >= 0; i--)
            {
                output[--count[array[i] / exp % Base]] = array[i];
            }

            for (var i = 0; i < n; i++)
            {
                array.Write(i, output[i]);
            }

            if (exp > int.MaxValue / Base)
            {
                break;
            }
        }
    }
}
