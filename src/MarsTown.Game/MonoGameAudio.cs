using MarsTown.Sound;
using AudioChannels = Microsoft.Xna.Framework.Audio.AudioChannels;
using SoundEffect = Microsoft.Xna.Framework.Audio.SoundEffect;

namespace MarsTown.Game;

/// <summary>
/// The audio device (015 D2): one MonoGame <see cref="SoundEffect"/> per kind, built from the bank's PCM (mono, 16-bit,
/// 22050 Hz), with no file. The only sound code that touches the device; it has no logic, so no test uses it. Opening
/// or playing may throw without a device; <see cref="SoundPlayer"/> turns that into its one note.
/// </summary>
public sealed class MonoGameAudio : IAudioPort, IDisposable
{
    private readonly Dictionary<SoundKind, SoundEffect> effects;

    public MonoGameAudio(IReadOnlyDictionary<SoundKind, short[]> bank)
    {
        ArgumentNullException.ThrowIfNull(bank);
        effects = bank.ToDictionary(e => e.Key, e => new SoundEffect(SoundBank.ToBytes(e.Value), SoundBank.SampleRate, AudioChannels.Mono));
    }

    public void Play(SoundKind kind, float volume)
    {
        if (effects.TryGetValue(kind, out var effect))
        {
            effect.Play(Math.Clamp(volume, 0f, 1f), 0f, 0f);
        }
    }

    public void Dispose()
    {
        foreach (var effect in effects.Values)
        {
            effect.Dispose();
        }
    }
}
