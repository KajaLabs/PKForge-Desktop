// The shared services were written against a handful of Android and Java types. Each one here is that
// type as far as PKForge uses it, on top of SDL's sound, so those files build as they are upstream.

namespace Java.Lang
{
    /// <summary>Android's own failures. Nothing throws it here but the players below.</summary>
    public class Exception(string? message = null) : System.Exception(message);

    public sealed class IllegalStateException(string? message = null) : Exception(message);

    public class Object : IDisposable
    {
        public void Dispose() { }
    }
}

namespace Java.IO
{
    public sealed class IOException(string? message = null) : Java.Lang.Exception(message);
}

namespace Android.Content
{
    public sealed class Context
    {
        public const string AudioService = "audio";
        public static Context Only { get; } = new();
        /// <summary>None of Android's services is here: the callers do without.</summary>
        public object? GetSystemService(string name) => null;
    }
}

namespace Android.App
{
    public static class Application
    {
        public static Android.Content.Context Context => Android.Content.Context.Only;
    }
}

namespace Android.Media
{
    public enum AudioUsageKind { Media, Game }
    public enum AudioContentType { Music, Sonification }
    public enum AudioFocus { Gain, Loss, LossTransient, LossTransientCanDuck }
    public enum AudioFocusRequest { Failed, Granted }

    public sealed class AudioAttributes
    {
        public sealed class Builder
        {
            public Builder SetUsage(AudioUsageKind kind) => this;
            public Builder SetContentType(AudioContentType kind) => this;
            public AudioAttributes Build() => new();
        }
    }

    /// <summary>Desktops mix every program's sound: nobody asks for the floor, so these only have to exist.</summary>
    public sealed class AudioManager
    {
        public interface IOnAudioFocusChangeListener { void OnAudioFocusChange(AudioFocus focusChange); }
        public bool IsMusicActive => false;
        public AudioFocusRequest RequestAudioFocus(AudioFocusRequestClass request) => AudioFocusRequest.Granted;
        public void AbandonAudioFocusRequest(AudioFocusRequestClass request) { }
    }

    public sealed class AudioFocusRequestClass
    {
        public sealed class Builder(AudioFocus kind)
        {
            public AudioFocus Kind => kind;
            public Builder SetAudioAttributes(AudioAttributes attributes) => this;
            public Builder SetWillPauseWhenDucked(bool on) => this;
            public Builder SetAcceptsDelayedFocusGain(bool on) => this;
            public Builder SetOnAudioFocusChangeListener(AudioManager.IOnAudioFocusChangeListener listener) => this;
            public AudioFocusRequestClass Build() => new();
        }
    }
}
