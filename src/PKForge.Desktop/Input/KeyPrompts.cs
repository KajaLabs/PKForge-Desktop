using PKForge.Chrome;
using SkiaSharp;
using SkiaSharp.Views.Maui.Controls;

namespace PKForge.App;

/// <summary>
/// What the prompts show: the keyboard's keys, or a controller's buttons. It is whichever the player used last.
/// A key takes the very place of its button, so no screen is laid out again.
/// </summary>
internal static class KeyPrompts
{
    private static bool? _keyboard;

    public static bool Keyboard => _keyboard ??= !Gamepads.Any;

    /// <summary>The player used the keyboard, or a controller.</summary>
    public static void Use(bool keyboard)
    {
        if (Keyboard == keyboard) return;
        _keyboard = keyboard;
        // Every painted part is kept by this number.
        ColorTheme.Repaint();
        foreach (var window in Application.Current?.Windows ?? [])
            foreach (var canvas in ((IVisualTreeElement)window).GetVisualTreeDescendants().OfType<SKCanvasView>().ToList())
                canvas.InvalidateSurface();
    }

    /// <summary>A button's name in a sentence, or its key's.</summary>
    public static string Name(string button) => !Keyboard ? button : button switch
    {
        "A" => "Enter",
        "B" => "Esc",
        "X" => "S",
        "Y" => "A",
        "L" => "Q",
        "R" => "W",
        "LR" => "Q W",
        "+" => "Tab",
        "-" or "−" => "E",
        "R3" => "C",
        "RS" => "J L",
        _ => button,
    };

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SKImage?> Caps = new(StringComparer.Ordinal);

    /// <summary>The key cap for a button's glyph, its letters cut out; null when it has none.</summary>
    public static SKImage? Art(string glyph) => Caps.GetOrAdd(glyph, static glyph => Drawn(glyph) is { } rows ? Cap(rows) : null);

    private const int Side = 30;

    private static string[]? Drawn(string glyph) => glyph switch
    {
        "A" => Enter,
        "▲" or "↑" => Arrow,
        "▼" or "↓" => [.. Arrow.Reverse()],
        "◀" => Turned([.. Arrow]),
        "▶" => [.. Turned(Arrow).Select(row => new string([.. row.Reverse()]))],
        "+-" => Cross,
        "B" or "+" or "LR" or "RS" => Word(Name3(glyph), Small),
        "X" or "Y" or "L" or "R" or "-" or "−" or "R3" => Word(Name3(glyph), Large),
        _ => null,
    };

    // Not by the mode: the art is asked for on any thread, while it may change.
    private static string Name3(string glyph) => glyph switch
    {
        "B" => "ESC", "+" => "TAB", "LR" => "Q W", "RS" => "J L", "X" => "S", "Y" => "A", "L" => "Q", "R" => "W", "R3" => "C", _ => "E",
    };

    private static readonly string[] Enter =
    [
        ".........##",
        ".........##",
        "...#.....##",
        "..##.....##",
        ".##########",
        "###########",
        ".##########",
        "..##.......",
        "...#.......",
    ];

    private static readonly string[] Arrow =
    [
        ".....##.....",
        "....####....",
        "...######...",
        "..########..",
        ".##########.",
        "############",
        "....####....",
        "....####....",
        "....####....",
        "....####....",
    ];

    private static readonly string[] Cross =
    [
        "......##......",
        ".....####.....",
        "....######....",
        "..............",
        "..#........#..",
        ".##........##.",
        "###........###",
        "###........###",
        ".##........##.",
        "..#........#..",
        "..............",
        "....######....",
        ".....####.....",
        "......##......",
    ];

    // Rows of a letter, from the top; each cell is two pixels.
    private static readonly Dictionary<char, string[]> Small = new()
    {
        ['A'] = [".#.", "#.#", "###", "#.#", "#.#"], ['B'] = ["##.", "#.#", "##.", "#.#", "##."], ['C'] = [".##", "#..", "#..", "#..", ".##"],
        ['E'] = ["###", "#..", "##.", "#..", "###"], ['J'] = ["..#", "..#", "..#", "#.#", ".#."], ['L'] = ["#..", "#..", "#..", "#..", "###"],
        ['Q'] = [".#.", "#.#", "#.#", "##.", ".##"], ['S'] = [".##", "#..", ".#.", "..#", "##."], ['T'] = ["###", ".#.", ".#.", ".#.", ".#."],
        ['W'] = ["#.#.#", "#.#.#", "#.#.#", "#.#.#", ".#.#."], [' '] = [".", ".", ".", ".", "."],
    };

    private static readonly Dictionary<char, string[]> Large = new()
    {
        ['A'] = [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"], ['C'] = [".###.", "#...#", "#....", "#....", "#....", "#...#", ".###."],
        ['E'] = ["#####", "#....", "#....", "####.", "#....", "#....", "#####"], ['Q'] = [".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#"],
        ['S'] = [".####", "#....", "#....", ".###.", "....#", "....#", "####."], ['W'] = ["#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#"],
    };

    private static string[] Word(string word, Dictionary<char, string[]> letters) =>
    [
        .. Enumerable.Range(0, letters[word[0]].Length)
            .Select(row => string.Join('.', word.Select(letter => letters[letter][row])))
            .Select(row => string.Concat(row.Select(cell => new string(cell, 2))))
            .SelectMany(row => new[] { row, row }),
    ];

    private static string[] Turned(string[] rows) => [.. Enumerable.Range(0, rows[0].Length).Select(x => new string([.. rows.Select(row => row[x])]))];

    private static SKImage? Cap(string[] rows)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(Side, Side, SKColorType.Rgba8888, SKAlphaType.Premul));
        bitmap.Erase(SKColors.Transparent);
        const int top = 2, bottom = 28;
        for (var y = top; y < bottom; y++)
        {
            var edge = Math.Min(y - top, bottom - 1 - y);
            var inset = edge switch { 0 => 4, 1 => 2, 2 or 3 => 1, _ => 0 };
            for (var x = inset; x < Side - inset; x++) bitmap.SetPixel(x, y, SKColors.White);
        }
        // The front of the key: a line that sets its face apart from it.
        for (var x = 3; x < Side - 3; x++) bitmap.SetPixel(x, bottom - 4, SKColors.Transparent);
        var (left, over) = ((Side - rows[0].Length) / 2, top + (bottom - 4 - top - rows.Length) / 2);
        for (var y = 0; y < rows.Length; y++)
            for (var x = 0; x < rows[y].Length; x++)
                if (rows[y][x] == '#') bitmap.SetPixel(left + x, over + y, SKColors.Transparent);
        return SKImage.FromBitmap(bitmap);
    }
}
