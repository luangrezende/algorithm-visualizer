using AlgorithmVisualizer.Core.Sorting;

namespace AlgorithmVisualizer.Tests;

public class SortingTests
{
    public static TheoryData<string, InputShape, int> Cases()
    {
        var data = new TheoryData<string, InputShape, int>();
        foreach (var algorithm in SortCatalog.All)
        {
            foreach (var shape in Enum.GetValues<InputShape>())
            {
                foreach (var size in new[] { 2, 17, 128 })
                {
                    data.Add(algorithm.Id, shape, size);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Sorts_and_trace_replays_to_the_same_result(string id, InputShape shape, int size)
    {
        var input = InputFactory.Create(size, shape, seed: 42);
        var expected = input.Order().ToArray();

        var trace = SortCatalog.Find(id)!.Run(input);

        Assert.Equal(expected, trace.Result);
        Assert.Equal(expected, trace.Replay());
        Assert.Equal(input, trace.Input);
    }

    [Fact]
    public void Every_algorithm_has_a_unique_id()
    {
        var ids = SortCatalog.All.Select(a => a.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Radix_sort_never_compares()
    {
        var trace = SortCatalog.Find("radix")!.Run(InputFactory.Create(200, InputShape.Random, 1));
        Assert.Equal(0, trace.Comparisons);
    }

    [Fact]
    public void Insertion_sort_is_cheap_on_nearly_sorted_input()
    {
        var insertion = SortCatalog.Find("insertion")!;
        var nearly = insertion.Run(InputFactory.Create(300, InputShape.NearlySorted, 3));
        var random = insertion.Run(InputFactory.Create(300, InputShape.Random, 3));
        Assert.True(nearly.StepCount * 10 < random.StepCount);
    }

    [Fact]
    public void Input_factory_is_deterministic_per_seed()
    {
        Assert.Equal(
            InputFactory.Create(64, InputShape.Random, 7),
            InputFactory.Create(64, InputShape.Random, 7));
        Assert.NotEqual(
            InputFactory.Create(64, InputShape.Random, 7),
            InputFactory.Create(64, InputShape.Random, 8));
    }

    [Fact]
    public void Steps_as_bytes_are_little_endian_ints()
    {
        var trace = SortCatalog.Find("bubble")!.Run([2, 1]);
        var bytes = trace.StepsAsBytes();
        Assert.Equal(trace.Steps.Length * 4, bytes.Length);
        Assert.Equal(trace.Steps[^1], BitConverter.ToInt32(bytes, bytes.Length - 4));
    }
}
