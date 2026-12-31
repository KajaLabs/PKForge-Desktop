using PKForge.Domain;

namespace PKForge.App.Audio;

/// <summary>Plays a source to its end from a thread of its own, a little ahead of what is heard.</summary>
internal sealed class PcmPlayer(IPcmSource source, double aheadSeconds = 0.5) : IDisposable
{
    private const int ChunkFrames = 2048;

    private readonly SoundStream _out = new();
    private readonly ManualResetEventSlim _go = new(false);
    private readonly Lock _gate = new();
    private Thread? _thread;
    private volatile bool _closed;

    /// <summary>There is nothing more to hear; with the reason when it broke. On a thread of its own.</summary>
    public event Action<string?>? Ended;
    /// <summary>After each piece that was read.</summary>
    public Action? Read { get; init; }

    public float Volume { set => _out.Volume = value; }
    public long Heard => _out.Heard;
    public bool IsClosed => _closed;

    public void Start()
    {
        lock (_gate)
        {
            if (_closed) throw new Java.Lang.IllegalStateException("The player is closed.");
            _out.Play();
            _go.Set();
            if (_thread is not null) return;
            _thread = new Thread(Run) { IsBackground = true, Name = "PKForge sound", Priority = ThreadPriority.AboveNormal };
            _thread.Start();
        }
    }

    public void Pause()
    {
        lock (_gate)
        {
            if (_closed) return;
            _go.Reset();
            _out.Pause();
        }
    }

    private void Run()
    {
        string? broke = null;
        try
        {
            var chunk = new short[ChunkFrames * 2];
            var ahead = (long)(aheadSeconds * Sound.Rate);
            while (!_closed)
            {
                _go.Wait();
                if (_closed) break;
                if (_out.Waiting > ahead) { Thread.Sleep(10); continue; }
                var frames = source.Read(chunk);
                Read?.Invoke();
                if (frames == 0) { _out.Finish(); break; }
                _out.Write(chunk.AsSpan(0, frames * 2));
            }
            var (last, since) = (long.MaxValue, System.Diagnostics.Stopwatch.StartNew());
            while (!_closed && _out.Waiting is > 0 and var left)
            {
                _go.Wait();
                Thread.Sleep(15);
                if (left < last || !_go.IsSet) { last = left; since.Restart(); }
                else if (since.ElapsedMilliseconds > 1000) break; // the output went away: it will not go further
            }
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or Java.Lang.Exception) { broke = error.Message; }
        bool closed;
        lock (_gate)
        {
            closed = _closed;
            _closed = true;
            Free();
        }
        if (!closed) Ended?.Invoke(broke);
    }

    /// <summary>The thread lets everything go as it ends: it may be in the middle of reading.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_closed) return;
            _closed = true;
            _out.Pause();
            _go.Set();
            if (_thread is null) Free();
        }
    }

    private void Free()
    {
        source.Dispose();
        _out.Dispose();
    }
}
