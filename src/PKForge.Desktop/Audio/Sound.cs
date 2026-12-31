using System.Runtime.InteropServices;
using PKForge.Domain;
using SDL;
using static SDL.SDL3;
using static SDL.SDL3_mixer;

namespace PKForge.App.Audio;

/// <summary>The computer's sound output, opened once and shared: every track and sound is a stream mixed into it.</summary>
internal static unsafe class Sound
{
    /// <summary>What everything is decoded to: 16-bit stereo at this rate.</summary>
    public const int Rate = 44100, FrameBytes = 4;

    private static readonly Lock Gate = new();
    private static SDL_AudioDeviceID _device;
    private static bool _decoders;

    public static SDL_AudioSpec Spec => new() { format = SDL_AUDIO_S16, channels = 2, freq = Rate };

    /// <summary>The output, opened the first time it is needed; one that is refused is asked for again the next time.</summary>
    public static SDL_AudioDeviceID Device
    {
        get
        {
            lock (Gate)
            {
                if (_device != 0) return _device;
                if (!SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_AUDIO)) throw new InvalidOperationException($"No sound output: {SDL_GetError()}");
                var spec = Spec;
                _device = SDL_OpenAudioDevice(SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK, &spec);
                if (_device == 0) throw new InvalidOperationException($"No sound output: {SDL_GetError()}");
                return _device;
            }
        }
    }

    /// <summary>Readies the decoders (Ogg, FLAC, MP3, WAV, Opus...).</summary>
    public static void NeedDecoders()
    {
        lock (Gate)
        {
            if (_decoders) return;
            if (!MIX_Init()) throw new InvalidOperationException($"The sound files can't be read: {SDL_GetError()}");
            _decoders = true;
        }
    }
}

/// <summary>Reads a sound file from its start, whatever its format, as 16-bit stereo at <see cref="Sound.Rate"/>.</summary>
internal sealed unsafe class FileSource : IPcmSource
{
    private MIX_AudioDecoder* _decoder;

    public FileSource(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("The file is not there any more.", path);
        Sound.NeedDecoders();
        _decoder = MIX_CreateAudioDecoder(path, 0);
        if (_decoder is null) throw new InvalidOperationException($"This file can't be played: {SDL_GetError()}");
    }

    public int Read(Span<short> stereo)
    {
        if (_decoder is null) return 0;
        var spec = Sound.Spec;
        fixed (short* to = stereo)
        {
            var bytes = MIX_DecodeAudio(_decoder, (nint)to, stereo.Length / 2 * Sound.FrameBytes, &spec);
            if (bytes < 0) throw new InvalidOperationException(SDL_GetError());
            return bytes / Sound.FrameBytes;
        }
    }

    /// <summary>The whole file.</summary>
    public static short[] ReadAll(string path)
    {
        using var source = new FileSource(path);
        var all = new List<short>();
        var chunk = new short[8192];
        while (source.Read(chunk) is > 0 and var frames) all.AddRange(chunk.AsSpan(0, frames * 2));
        return [.. all];
    }

    public void Dispose()
    {
        if (_decoder is null) return;
        MIX_DestroyAudioDecoder(_decoder);
        _decoder = null;
    }
}

/// <summary>One voice in the output. Silent until <see cref="Play"/>; its volume and its pauses are heard at once.</summary>
internal sealed unsafe class SoundStream : IDisposable
{
    private readonly Lock _gate = new();
    private SDL_AudioStream* _stream;
    private bool _playing;
    private long _given;

    public SoundStream()
    {
        _ = Sound.Device;
        var spec = Sound.Spec;
        _stream = SDL_CreateAudioStream(&spec, &spec);
        if (_stream is null) throw new InvalidOperationException($"No sound output: {SDL_GetError()}");
    }

    public void Play()
    {
        lock (_gate)
        {
            if (_stream is null || _playing) return;
            if (!SDL_BindAudioStream(Sound.Device, _stream)) throw new Java.Lang.IllegalStateException(SDL_GetError());
            _playing = true;
        }
    }

    public void Pause()
    {
        lock (_gate)
        {
            if (_stream is null || !_playing) return;
            SDL_UnbindAudioStream(_stream);
            _playing = false;
        }
    }

    public float Volume { set { lock (_gate) if (_stream is not null) SDL_SetAudioStreamGain(_stream, Math.Max(0, value)); } }

    /// <summary>How fast it is read: the pitch goes with it.</summary>
    public float Speed { set { lock (_gate) if (_stream is not null) SDL_SetAudioStreamFrequencyRatio(_stream, Math.Clamp(value, 0.01f, 100f)); } }

    public void Write(ReadOnlySpan<short> stereo)
    {
        lock (_gate)
        {
            if (_stream is null) return;
            fixed (short* from = stereo)
                if (!SDL_PutAudioStreamData(_stream, (nint)from, stereo.Length * sizeof(short))) throw new InvalidOperationException(SDL_GetError());
            _given += stereo.Length / 2;
        }
    }

    /// <summary>Nothing more comes: what is held back for the resampling is let through.</summary>
    public void Finish() { lock (_gate) if (_stream is not null) SDL_FlushAudioStream(_stream); }

    /// <summary>The frames given that the output has not taken yet.</summary>
    public long Waiting { get { lock (_gate) return _stream is null ? 0 : Math.Max(0, SDL_GetAudioStreamQueued(_stream)) / Sound.FrameBytes; } }

    /// <summary>The frames the output has taken.</summary>
    public long Heard { get { lock (_gate) return _stream is null ? _given : Math.Max(0, _given - Math.Max(0, SDL_GetAudioStreamQueued(_stream)) / Sound.FrameBytes); } }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_stream is null) return;
            SDL_DestroyAudioStream(_stream);
            _stream = null;
        }
    }
}
