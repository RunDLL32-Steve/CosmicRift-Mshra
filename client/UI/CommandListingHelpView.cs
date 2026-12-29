using Godot;
using RogueTrader.OriginalData;

namespace RogueTrader.Client;

/// <summary>
/// Help display only (RT-F369): shows the archived <c>infcmdlst.txt</c> command listing after it passes
/// <see cref="OriginalCommandListing.Load"/>'s pinned integrity check. No listed command is executed here.
/// With no path the view says the listing was not supplied; on an integrity failure it shows that text and no listing.
/// </summary>
public partial class CommandListingHelpView : CanvasLayer
{
    public const string NotSuppliedText = "Command listing not supplied.";
    public const string IntegrityFailureText = "Command listing failed its integrity check.";

    private string? _path;
    private Label? _text;

    /// <summary>The text currently shown (formatted listing, or one of the explicit fallback texts).</summary>
    public string DisplayedText { get; private set; } = NotSuppliedText;

    public CommandListingHelpView(string? path = null)
    {
        _path = path;
        Layer = 20;
    }

    public override void _Ready()
    {
        var root = new Control();
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var background = new ColorRect { Color = new Color("070b10"), MouseFilter = Control.MouseFilterEnum.Stop };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(background);
        var title = new Label { Text = "COMMAND LISTING", MouseFilter = Control.MouseFilterEnum.Ignore };
        title.Position = new Vector2(28, 16);
        title.AddThemeFontSizeOverride("font_size", 23);
        title.AddThemeColorOverride("font_color", new Color("d2dce1"));
        root.AddChild(title);
        var scroll = new ScrollContainer { Name = "CommandListing_scroll", Position = new Vector2(28, 56), Size = new Vector2(900, 640) };
        root.AddChild(scroll);
        _text = new Label { Name = "CommandListing_text", MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _text.AddThemeFontSizeOverride("font_size", 15);
        _text.AddThemeColorOverride("font_color", new Color("d2dce1"));
        _text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(_text);
        Refresh();
    }

    /// <summary>Shows the listing from <paramref name="path"/> (null shows the not-supplied text).</summary>
    public void Show(string? path)
    {
        _path = path;
        Refresh();
    }

    private void Refresh()
    {
        string text;
        if (string.IsNullOrEmpty(_path))
        {
            text = NotSuppliedText;
        }
        else
        {
            try
            {
                text = CommandListingHelp.Format(OriginalCommandListing.Load(_path));
            }
            catch (AssetIntegrityException)
            {
                text = IntegrityFailureText;
            }
        }
        DisplayedText = text;
        if (_text is not null)
            _text.Text = text;
    }
}
