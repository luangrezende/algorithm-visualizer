using System.Runtime.InteropServices;

namespace AlgorithmVisualizer.Core.Sorting;

/// <summary>What happened in one step of a sort. Stored as three ints: op, a, b.</summary>
public enum SortOp
{
    /// <summary>Compared the values at indices a and b.</summary>
    Compare = 0,

    /// <summary>Swapped the values at indices a and b.</summary>
    Swap = 1,

    /// <summary>Wrote value b into index a (merge and radix sort copy from a buffer).</summary>
    Write = 2,
}

/// <summary>
/// The full recording of one sort: the input, every step and the totals.
/// The UI replays it, so the animation shows exactly what the algorithm did.
/// </summary>
public sealed class SortTrace
{
    public const int IntsPerStep = 3;

    internal SortTrace(int[] input, int[] result, int[] steps, int comparisons, int writes)
    {
        Input = input;
        Result = result;
        Steps = steps;
        Comparisons = comparisons;
        Writes = writes;
    }

    public int[] Input { get; }

    public int[] Result { get; }

    /// <summary>Flat list of (op, a, b) triples.</summary>
    public int[] Steps { get; }

    public int StepCount => Steps.Length / IntsPerStep;

    public int Comparisons { get; }

    /// <summary>Writes into the array; a swap counts as two.</summary>
    public int Writes { get; }

    /// <summary>Steps as little-endian bytes, which Blazor hands to JavaScript as a Uint8Array without JSON.</summary>
    public byte[] StepsAsBytes() => MemoryMarshal.AsBytes(Steps.AsSpan()).ToArray();

    /// <summary>Applies the recorded steps to a copy of the input. Used by tests to prove the trace is faithful.</summary>
    public int[] Replay()
    {
        var a = (int[])Input.Clone();
        for (var i = 0; i < Steps.Length; i += IntsPerStep)
        {
            switch ((SortOp)Steps[i])
            {
                case SortOp.Swap:
                    (a[Steps[i + 1]], a[Steps[i + 2]]) = (a[Steps[i + 2]], a[Steps[i + 1]]);
                    break;
                case SortOp.Write:
                    a[Steps[i + 1]] = Steps[i + 2];
                    break;
            }
        }

        return a;
    }
}
