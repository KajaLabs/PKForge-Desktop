namespace PKForge.App.Services;

/// <summary>What a button is called in a sentence: itself, or on a computer the key that stands for it while the player is on the keyboard.</summary>
internal static class PadNames
{
    public static string Of(string button) =>
#if DESKTOP
        KeyPrompts.Name(button);
#else
        button;
#endif

    /// <summary>A text whose buttons stand in braces: "Press {A}".</summary>
    public static string In(string text)
    {
        foreach (var button in (ReadOnlySpan<string>)["A", "B", "X", "Y", "L", "R", "+"]) text = text.Replace($"{{{button}}}", Of(button));
#if DESKTOP
        if (KeyPrompts.Keyboard) text = text.Replace("Left stick or a finger moves the park, right stick or a pinch zooms.", "Drag the park to move it, the wheel or I and K zoom.").Replace("Leave the pad alone", "Leave the keys alone");
#endif
        return text;
    }
}
