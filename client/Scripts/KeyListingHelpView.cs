using Godot;
using RogueTrader.OriginalData;

namespace RogueTrader.Client;

/// <summary>
/// Keystroke Listing help (RT-F368): displays the archived <c>keys.txt</c> verbatim through
/// <see cref="KeyListingHelp.Format"/>, or an explicit not-supplied state. The listing is loaded through the
/// hash-guarded <see cref="OriginalKeyListing.Load"/> only from a caller-supplied path
/// (<c>RT_ROGUE_KEYS_TXT</c>); when none is supplied, or loading rejects the file, no defaults are invented.
/// Tokens stay as <c>~~&lt;n&gt;key</c>: mapping them to physical keys needs native evidence (RT-F026).
/// </summary>
public partial class KeyListingHelpView : CanvasLayer
{
    /// <summary>The exact state shown when no verified keys.txt is supplied.</summary>
    public const string NotSuppliedText = "original keys.txt not supplied";

    /// <summary>Environment variable naming a caller-supplied keys.txt outside the repository.</summary>
    public const string PathEnvironmentVariable = "RT_ROGUE_KEYS_TXT";

    public event Action? CloseRequested;

    private Label _body = null!;

    public KeyListingHelpView() => Layer = 7;

    /// <summary>The text currently displayed (formatted listing or the not-supplied state).</summary>
    public string DisplayText => _body?.Text ?? "";

    public override void _Ready()
    {
        var root = new Control { Name = "KeyListingHelp" };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = new ColorRect { Color = new Color(0.015f, 0.03f, 0.05f, 0.88f), MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(shade);
        var box = FlightHud.Panel();
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        box.OffsetLeft = -420;
        box.OffsetRight = 420;
        box.OffsetTop = -320;
        box.OffsetBottom = 320;
        root.AddChild(box);
        var column = FlightHud.Column(box);
        column.AddChild(FlightHud.Label("KEYSTROKE LISTING", 22, FlightHud.TextColor));
        column.AddChild(new HSeparator());
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        column.AddChild(scroll);
        _body = FlightHud.Label("", 13, FlightHud.TextColor);
        _body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(_body);
        var close = FlightHud.Button("CLOSE");
        close.Pressed += () => CloseRequested?.Invoke();
        column.AddChild(close);
    }

    /// <summary>
    /// Shows the listing at <paramref name="path"/>, loaded and provenance-checked by
    /// <see cref="OriginalKeyListing.Load"/>; a null/empty path or any load rejection shows the not-supplied state.
    /// </summary>
    public void Show(string? path)
    {
        if (_body is null) return;
        if (string.IsNullOrEmpty(path))
        {
            ShowNotSupplied();
            return;
        }
        try
        {
            ShowListing(OriginalKeyListing.Load(path));
        }
        catch (Exception)
        {
            ShowNotSupplied();
        }
    }

    /// <summary>Shows <paramref name="listing"/> formatted verbatim.</summary>
    public void ShowListing(OriginalKeyListing listing)
    {
        if (_body is null) return;
        _body.Text = KeyListingHelp.Format(listing);
        Visible = true;
    }

    /// <summary>Shows the explicit not-supplied state; never fabricates key defaults.</summary>
    public void ShowNotSupplied()
    {
        if (_body is null) return;
        _body.Text = NotSuppliedText;
        Visible = true;
    }

    public void Close() => Visible = false;
}
