using Dispatcher = Avalonia.Threading.Dispatcher;

namespace PKForge.App;

/// <summary>MAUI's MainThread has no desktop side: the same calls, on Avalonia's own thread.</summary>
public static class MainThread
{
    public static bool IsMainThread => Dispatcher.UIThread.CheckAccess();

    public static void BeginInvokeOnMainThread(Action action)
    {
        if (IsMainThread) action();
        else Dispatcher.UIThread.Post(action);
    }

    public static Task InvokeOnMainThreadAsync(Action action) => InvokeOnMainThreadAsync(() => { action(); return true; });

    public static Task<T> InvokeOnMainThreadAsync<T>(Func<T> func)
    {
        if (!IsMainThread) return Dispatcher.UIThread.InvokeAsync(func).GetTask();
        try { return Task.FromResult(func()); }
        catch (Exception error) { return Task.FromException<T>(error); }
    }

    public static Task InvokeOnMainThreadAsync(Func<Task> func) => IsMainThread ? func() : Dispatcher.UIThread.InvokeAsync(func);
    public static Task<T> InvokeOnMainThreadAsync<T>(Func<Task<T>> func) => IsMainThread ? func() : Dispatcher.UIThread.InvokeAsync(func);
}
