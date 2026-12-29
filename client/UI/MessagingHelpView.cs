using Godot;
using RogueTrader.OriginalData;

namespace RogueTrader.Client;

/// <summary>
/// Messaging System help (RT-F370): displays the formatted, hash-verified comms.txt only. Without a
/// caller-supplied file it shows an explicit not-supplied state. Help display only: no message routing.
/// </summary>
public partial class MessagingHelpView : CanvasLayer
{
    public event Action? CloseRequested;

    private TextEdit _text = null!;
    private Label _status = null!;

    public MessagingHelpView() => Layer = 15;

    /// <summary>Text currently displayed (formatted help, or the not-supplied / error state).</summary>
    public string DisplayText => _text?.Text ?? "";

    /// <summary>True while the not-supplied state is shown (no caller-supplied file was loaded).</summary>
    public bool IsNotSupplied { get; private set; } = true;

    public override void _Ready()
    {
        var root = new Control { Name = "MessagingHelpView" };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var background = new ColorRect { Color = new Color("070b10"), MouseFilter = Control.MouseFilterEnum.Stop };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(background);
        var title = new Label { Text = "MESSAGING SYSTEM", MouseFilter = Control.MouseFilterEnum.Ignore };
        title.Position = new Vector2(28, 16);
        title.AddThemeFontSizeOverride("font_size", 23);
        title.AddThemeColorOverride("font_color", new Color("d2dce1"));
        root.AddChild(title);
        _status = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        _status.Position = new Vector2(28, 47);
        _status.AddThemeFontSizeOverride("font_size", 13);
        _status.AddThemeColorOverride("font_color", new Color("97adb8"));
        root.AddChild(_status);
        var close = new Button { Text = "CLOSE  /  ESC", Name = "MessagingHelp_close", CustomMinimumSize = new Vector2(160, 33) };
        close.Position = new Vector2(28, 73);
        close.Pressed += () => CloseRequested?.Invoke();
        root.AddChild(close);
        _text = new TextEdit { Name = "MessagingHelp_text", Editable = false };
        _text.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _text.OffsetLeft = 28; _text.OffsetTop = 116; _text.OffsetRight = -28; _text.OffsetBottom = -16;
        root.AddChild(_text);
        ShowNotSupplied();
    }

    /// <summary>Displays the formatted text of <paramref name="help"/>. The "(hash-verified)" claim is shown only
    /// when <paramref name="hashVerified"/> is true, i.e. the document came from <see cref="OriginalMessagingHelp.Load"/>;
    /// a <see cref="OriginalMessagingHelp.Parse"/> result is unverified.</summary>
    public void Show(OriginalMessagingHelp help, bool hashVerified = false)
    {
        ArgumentNullException.ThrowIfNull(help);
        _text.Text = MessagingHelp.Format(help);
        _status.Text = $"Source: {help.SourceFile}" + (hashVerified ? " (hash-verified)" : "");
        IsNotSupplied = false;
    }

    /// <summary>Loads <paramref name="path"/> through the hash-guarded reader and displays it; an integrity failure shows an explicit error state.</summary>
    public void ShowFromFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        try
        {
            Show(OriginalMessagingHelp.Load(path), hashVerified: true);
        }
        catch (AssetIntegrityException exception)
        {
            _text.Text = "";
            _status.Text = $"Messaging help not loaded: {exception.Message}";
            IsNotSupplied = true;
        }
    }

    /// <summary>Explicit state when no caller-supplied comms.txt was provided.</summary>
    public void ShowNotSupplied()
    {
        _text.Text = "";
        _status.Text = "Messaging help not supplied: no hash-verified comms.txt was provided to this client.";
        IsNotSupplied = true;
    }
}
