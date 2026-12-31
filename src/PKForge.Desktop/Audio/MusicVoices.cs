using Android.Content;
using PKForge.App.Audio;
using PKForge.App.Services;
using PKForge.Domain;

namespace PKForge.App.Platforms.Android;

/// <summary>One track at work. Its events come on the main thread.</summary>
internal interface IMusicVoice : IDisposable
{
    void Start();
    /// <summary>Stops at once; <see cref="Start"/> goes on from there.</summary>
    void Pause();
    void SetVolume(float volume);
    /// <summary>What follows it may start now; it may still be ringing out.</summary>
    event Action? Due;
    /// <summary>There is nothing more of it to hear; with the reason when it broke.</summary>
    event Action<string?>? Over;
}

/// <summary>A file of the player's, read where it is.</summary>
internal sealed class FileVoice : IMusicVoice
{
    private readonly PcmPlayer _player;
    public event Action? Due;
    public event Action<string?>? Over;

    public FileVoice(Context context, string documentId)
    {
        _player = new PcmPlayer(new FileSource(documentId));
        _player.Ended += broke => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (broke is null) Due?.Invoke();
            Over?.Invoke(broke);
        });
    }

    public void Start() => _player.Start();
    public void Pause() => _player.Pause();
    public void SetVolume(float volume) => _player.Volume = volume;
    public void Dispose() => _player.Dispose();
}

/// <summary>One of PKForge's tracks, mixed by <see cref="LoopMixer"/> so it comes round to the exact sample.</summary>
internal sealed class LoopVoice : IMusicVoice
{
    private readonly LoopMixer _mixer;
    private readonly PcmPlayer _player;
    private readonly string _name;
    private long? _entered;
    private bool _seamTold;

    public event Action? Due;
    public event Action<string?>? Over;

    public LoopVoice(Context context, MusicLoop loop, bool repeats)
    {
        _name = loop.Track.Title;
        _mixer = new LoopMixer(loop, Sound.Rate, file => new FileSource(AppPackage.PathOf("music/" + file))) { Repeats = repeats };
        _player = new PcmPlayer(new Mixed(_mixer)) { Read = Watch };
        _player.Ended += broke =>
        {
            if (broke is not null) AppLog.Warn("music", $"{_name} stopped: {broke}");
            MainThread.BeginInvokeOnMainThread(() => Over?.Invoke(broke));
        };
    }

    // On the player's thread, after each piece.
    private void Watch()
    {
        if (_mixer.Entries is { } entries && entries.Last != _entered) PerfTrace.Music(_name, (_entered = entries.Last).Value);
        if (_seamTold || _mixer.Seam is not { } seam) return;
        _seamTold = true;
        var wait = (int)Math.Max(0, (seam - _player.Heard) * 1000 / Sound.Rate);
        _ = Task.Delay(wait).ContinueWith(_ => MainThread.BeginInvokeOnMainThread(() => { if (!_player.IsClosed) Due?.Invoke(); }), TaskScheduler.Default);
    }

    public void Start() => _player.Start();
    public void Pause() => _player.Pause();
    public void SetVolume(float volume) => _player.Volume = volume;
    public void Dispose() => _player.Dispose();

    private sealed class Mixed(LoopMixer mixer) : IPcmSource
    {
        public int Read(Span<short> stereo) => mixer.Read(stereo);
        public void Dispose() => mixer.Dispose();
    }
}
