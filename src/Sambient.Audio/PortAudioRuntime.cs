using PortAudioSharp;

namespace Sambient.Audio;

/// <summary>Reference-counted PortAudio initialisation shared by the output and input streams.</summary>
internal static class PortAudioRuntime
{
    private static readonly object Gate = new();
    private static int _count;

    public static void Acquire() { lock (Gate) { if (_count++ == 0) PortAudio.Initialize(); } }
    public static void Release() { lock (Gate) { if (--_count == 0) PortAudio.Terminate(); } }
}
