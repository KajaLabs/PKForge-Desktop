using Avalonia.Input;
using PKForge.App;
using PKForge.App.Services;
using SDL;

namespace PKForge.Desktop.Tests;

public class InputTests
{
    private readonly List<string> _said = [];
    private long _now;

    private Pad Make(bool shoulders = false) => new(b => { _said.Add($"+{b}"); return true; }, b => _said.Add($"-{b}"), () => shoulders, () => _now);

    [Fact]
    public void AHeldDirectionStepsAgainUntilItIsLetGo()
    {
        var pad = Make();
        pad.Down(this, PadButton.Down);
        foreach (var at in new[] { 319, 320, 399, 400 }) { _now = at; pad.Tick(); }
        pad.Up(this, PadButton.Down);
        _now = 5000;
        pad.Tick();
        Assert.Equal(["+Down", "+Down", "+Down", "-Down"], _said);
    }

    [Fact]
    public void AKeyRepeatedByTheSystemIsOnePress()
    {
        var pad = Make();
        pad.Down(this, PadButton.A);
        pad.Down(this, PadButton.A);
        _now = 5000;
        pad.Tick();
        Assert.Equal(["+A"], _said);
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    public void ShouldersRepeatOnlyWhereTheyTurnPages(bool turns, int presses)
    {
        var pad = Make(turns);
        pad.Down(this, PadButton.R);
        _now = 380;
        pad.Tick();
        Assert.Equal(presses, _said.Count(s => s == "+R"));
    }

    [Fact]
    public void AnUnpluggedControllerLetsGoOfItsButtonsOnly()
    {
        var pad = Make();
        pad.Down("pad", PadButton.A);
        pad.Down("keys", PadButton.B);
        pad.LetGo("pad");
        Assert.Equal(["+A", "+B", "-A"], _said);
    }

    [Fact]
    public void EveryButtonHasAKey()
    {
        var reached = Enum.GetValues<PhysicalKey>().Select(KeyboardPad.ByPlace).OfType<PadButton>().ToHashSet();
        Assert.Empty(Enum.GetValues<PadButton>().Except(reached));
    }

    [Fact]
    public void TheStickKeysAreNoButtons() =>
        Assert.All(new[] { PhysicalKey.I, PhysicalKey.J, PhysicalKey.K, PhysicalKey.L }, key =>
        {
            Assert.Null(KeyboardPad.ByPlace(key));
            Assert.NotEqual(default, KeyboardPad.StickWay(key));
        });

    // The key shown for a button is the key that presses it.
    [Theory]
    [InlineData("A", PhysicalKey.Enter, PadButton.A)]
    [InlineData("B", PhysicalKey.Escape, PadButton.B)]
    [InlineData("X", PhysicalKey.S, PadButton.X)]
    [InlineData("Y", PhysicalKey.A, PadButton.Y)]
    [InlineData("L", PhysicalKey.Q, PadButton.L)]
    [InlineData("R", PhysicalKey.W, PadButton.R)]
    [InlineData("+", PhysicalKey.Tab, PadButton.Start)]
    [InlineData("-", PhysicalKey.E, PadButton.Select)]
    [InlineData("R3", PhysicalKey.C, PadButton.R3)]
    public void PromptsShowTheKeyThatWorks(string glyph, PhysicalKey key, PadButton button)
    {
        KeyPrompts.Use(keyboard: true);
        Assert.Equal(button, KeyboardPad.ByPlace(key));
        var name = key switch { PhysicalKey.Escape => "Esc", _ => key.ToString() };
        Assert.Equal(name, KeyPrompts.Name(glyph));
        Assert.NotNull(KeyPrompts.Art(glyph));
    }

    [Theory]
    [InlineData("▲")] [InlineData("▼")] [InlineData("◀")] [InlineData("▶")] [InlineData("LR")] [InlineData("RS")] [InlineData("−")] [InlineData("+-")]
    public void EveryOtherPromptHasAKeyToo(string glyph) => Assert.Equal(30, KeyPrompts.Art(glyph)!.Width);

    [Fact]
    public void TheLetterOnTheButtonDecides()
    {
        Assert.Equal(PadButton.A, Gamepads.Face(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH, SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_A));
        Assert.Equal(PadButton.A, Gamepads.Face(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST, SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_A));
        Assert.Equal(PadButton.A, Gamepads.Face(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH, SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_CROSS));
        Assert.Equal(PadButton.B, Gamepads.Face(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST, SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_UNKNOWN));
    }

    [Fact]
    public void ADriftingStickIsStill()
    {
        Assert.Equal(0, Gamepads.Past(0.2f));
        Assert.Equal(-1, Gamepads.Past(-1f), 3);
        Assert.Null(Gamepads.Way(0.3f, 0.1f, null));
        Assert.Equal(PadButton.Up, Gamepads.Way(0.1f, -0.9f, null));
        Assert.Equal(PadButton.Right, Gamepads.Way(0.7f, 0.75f, PadButton.Right));
    }
}
