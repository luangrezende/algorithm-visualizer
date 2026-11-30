namespace AlgorithmVisualizer.Core.Sorting;

/// <summary>
/// The array an algorithm sorts. Reading a value is free; comparing, swapping and writing are recorded,
/// so algorithms read like ordinary code and the trace comes for free.
/// </summary>
public sealed class TracedArray
{
    private readonly int[] _items;
    private readonly List<int> _steps = [];
    private int _comparisons;
    private int _writes;

    public TracedArray(int[] input)
    {
        ArgumentNullException.ThrowIfNull(input);
        _items = (int[])input.Clone();
    }

    public int Length => _items.Length;

    public int this[int index] => _items[index];

    /// <summary>Compares the values at <paramref name="i"/> and <paramref name="j"/> (negative, zero or positive).</summary>
    public int Compare(int i, int j)
    {
        Record(SortOp.Compare, i, j);
        _comparisons++;
        return _items[i].CompareTo(_items[j]);
    }

    public bool Less(int i, int j) => Compare(i, j) < 0;

    /// <summary>
    /// Compares two values that live outside the array (a pivot or a merge buffer),
    /// highlighting <paramref name="showA"/> and <paramref name="showB"/> on screen.
    /// </summary>
    public int CompareValues(int x, int y, int showA, int showB)
    {
        Record(SortOp.Compare, showA, showB);
        _comparisons++;
        return x.CompareTo(y);
    }

    public void Swap(int i, int j)
    {
        if (i == j)
        {
            return;
        }

        Record(SortOp.Swap, i, j);
        _writes += 2;
        (_items[i], _items[j]) = (_items[j], _items[i]);
    }

    public void Write(int index, int value)
    {
        Record(SortOp.Write, index, value);
        _writes++;
        _items[index] = value;
    }

    internal SortTrace ToTrace(int[] input) =>
        new(input, (int[])_items.Clone(), [.. _steps], _comparisons, _writes);

    private void Record(SortOp op, int a, int b)
    {
        _steps.Add((int)op);
        _steps.Add(a);
        _steps.Add(b);
    }
}
