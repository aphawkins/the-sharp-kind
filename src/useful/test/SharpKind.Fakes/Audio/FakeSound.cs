// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using SharpKind.Audio;

namespace SharpKind.Fakes.Audio;

// Minimal in-test fake implementation of ISound that counts what was played.
public sealed class FakeSound : ISound
{
    private readonly Dictionary<string, int> _playCounts = [with(StringComparer.Ordinal)];

    public int PlayLoopCount { get; private set; }

    public int StopLoopCount { get; private set; }

    public string? LastLoopSample { get; private set; }

    public float LastVolume { get; private set; }

    public float LastPan { get; private set; }

    public double LastPitch { get; private set; }

    public int PlayMusicCount { get; private set; }

    public int StopMusicCount { get; private set; }

    public int PlayCount(string sfxType)
        => _playCounts.GetValueOrDefault(sfxType);

    public void Play(string musicType, bool repeat)
        => PlayMusicCount++;

    public void Play(string sfxType, float volume, float pan, double pitch)
    {
        _playCounts[sfxType] = PlayCount(sfxType) + 1;
        LastVolume = volume;
        LastPan = pan;
        LastPitch = pitch;
    }

    public void StopMusic()
        => StopMusicCount++;

    public void PlayLoop(string sfxType, double pitch)
    {
        PlayLoopCount++;
        LastLoopSample = sfxType;
    }

    public void StopLoop()
        => StopLoopCount++;
}
