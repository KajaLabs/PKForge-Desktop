using PKForge.App.Audio;

namespace Android.Media;

/// <summary>Plays one file, with the members of Android's player the shared services call.</summary>
public sealed class MediaPlayer
{
    public sealed class ErrorEventArgs : EventArgs { public bool Handled { get; set; } }

    private string? _path;
    private PcmPlayer? _player;
    private float _volume = 1;

    public event EventHandler? Completion;
    public event EventHandler<ErrorEventArgs>? Error;

    public void SetAudioAttributes(AudioAttributes attributes) { }
    public void SetDataSource(string path) => _path = path;

    public void Prepare()
    {
        _player = new PcmPlayer(new FileSource(_path ?? throw new Java.Lang.IllegalStateException("No file.")), 0.25) { Volume = _volume };
        _player.Ended += broke =>
        {
            if (broke is not null && Error is { } told) told(this, new());
            else Completion?.Invoke(this, EventArgs.Empty);
        };
    }

    private PcmPlayer Ready => _player ?? throw new Java.Lang.IllegalStateException("The player is not ready.");
    public void Start() => Ready.Start();
    public void Stop() => _player?.Pause();
    public int CurrentPosition => (int)(Ready.Heard * 1000 / Sound.Rate);

    public void SetVolume(float left, float right)
    {
        _volume = left;
        if (_player is not null) _player.Volume = left;
    }

    public void Release() => _player?.Dispose();
}

/// <summary>Short sounds held in memory, several at once.</summary>
public sealed class SoundPool
{
    public sealed class LoadCompleteEventArgs(int sample, int status) : EventArgs
    {
        public int SampleId => sample;
        public int Status => status;
    }

    public sealed class Builder
    {
        private int _streams = 1;
        public Builder SetMaxStreams(int count) { _streams = count; return this; }
        public Builder SetAudioAttributes(AudioAttributes attributes) => this;
        public SoundPool Build() => new(_streams);
    }

    private readonly int _most;
    private readonly Lock _gate = new();
    private readonly Dictionary<int, short[]> _samples = [];
    private readonly List<(int Id, SoundStream Stream)> _sounding = [];
    private int _loaded, _played;

    private SoundPool(int most) => _most = most;

    public event EventHandler<LoadCompleteEventArgs>? LoadComplete;

    public int Load(string path, int priority)
    {
        var id = Interlocked.Increment(ref _loaded);
        _ = Task.Run(() =>
        {
            var status = 0;
            try { var pcm = FileSource.ReadAll(path); lock (_gate) _samples[id] = pcm; }
            catch (Exception error) when (error is IOException or InvalidOperationException or UnauthorizedAccessException or DllNotFoundException) { status = 1; }
            LoadComplete?.Invoke(this, new(id, status));
        });
        return id;
    }

    /// <returns>The sound's own number, 0 when it could not be heard.</returns>
    public int Play(int sample, float left, float right, int priority, int loop, float rate)
    {
        lock (_gate)
        {
            for (var i = _sounding.Count - 1; i >= 0; i--)
                if (_sounding[i].Stream.Waiting == 0) { _sounding[i].Stream.Dispose(); _sounding.RemoveAt(i); }
            if (!_samples.TryGetValue(sample, out var pcm)) return 0;
            while (_sounding.Count >= _most) { _sounding[0].Stream.Dispose(); _sounding.RemoveAt(0); }
            try
            {
                var stream = new SoundStream { Volume = left, Speed = rate };
                stream.Write(pcm);
                stream.Finish();
                stream.Play();
                var id = ++_played;
                _sounding.Add((id, stream));
                return id;
            }
            catch (InvalidOperationException) { return 0; } // no output: the sound is only missing
        }
    }

    public void Stop(int id)
    {
        lock (_gate)
        {
            var at = _sounding.FindIndex(s => s.Id == id);
            if (at < 0) return;
            _sounding[at].Stream.Dispose();
            _sounding.RemoveAt(at);
        }
    }
}
