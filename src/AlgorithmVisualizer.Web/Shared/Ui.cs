using System.Globalization;
using System.Runtime.InteropServices;

namespace AlgorithmVisualizer.Web.Shared;

public enum PlayState
{
    Ready,
    Running,
    Paused,
    Done,
}

public static class Ui
{
    private static readonly string[] LaneColors =
        ["#7c9cff", "#ff8fb1", "#3ddc97", "#ffb86b", "#b38cff", "#5fd3f3", "#f5e663", "#ff6b81", "#9ad16b", "#e7a6ff"];

    public static string Color(int index) => LaneColors[index % LaneColors.Length];

    /// <summary>Slider 0..100 to steps per second on a log scale: 10 .. 100,000.</summary>
    public static int StepsPerSecond(int slider) => (int)Math.Round(10 * Math.Pow(10, slider / 25.0));

    public static string Number(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>Int arrays travel to JavaScript as raw bytes (a Uint8Array), skipping JSON.</summary>
    public static byte[] Bytes(int[] values) => MemoryMarshal.AsBytes(values.AsSpan()).ToArray();

    public static string PlayLabel(PlayState state) => state switch
    {
        PlayState.Running => "Pause",
        PlayState.Paused => "Resume",
        PlayState.Done => "Replay",
        _ => "Start",
    };
}
