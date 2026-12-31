using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using HorizontalAlignment = Avalonia.Layout.HorizontalAlignment;

namespace PKForge.App;

/// <summary>A small window for what keeps PKForge from starting, before there is any PKForge to show it.</summary>
internal static class Notice
{
    private static string _text = "";

    public static void Show(string text)
    {
        Console.Error.WriteLine(_text = text);
        try { AppBuilder.Configure<NoticeApp>().UsePlatformDetect().StartWithClassicDesktopLifetime([]); }
        // No screen to show it on: it was said above.
        catch (Exception error) { Console.Error.WriteLine(error.Message); }
    }

    private sealed class NoticeApp : Avalonia.Application
    {
        public override void Initialize()
        {
            Styles.Add(new Avalonia.Themes.Fluent.FluentTheme());
            RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        }

        public override void OnFrameworkInitializationCompleted()
        {
            base.OnFrameworkInitializationCompleted();
            if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;
            var close = new Avalonia.Controls.Button { Content = "OK", MinWidth = 90, IsDefault = true, IsCancel = true,
                HorizontalAlignment = HorizontalAlignment.Right, HorizontalContentAlignment = HorizontalAlignment.Center };
            var window = new Avalonia.Controls.Window
            {
                Title = "PKForge", SizeToContent = SizeToContent.WidthAndHeight, MinWidth = 300, MaxWidth = 560, CanResize = false,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = new StackPanel
                {
                    Margin = new(24), Spacing = 20,
                    Children = { new TextBlock { Text = _text, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, close },
                },
            };
            close.Click += (_, _) => window.Close();
            desktop.MainWindow = window;
        }
    }
}
