using Godot;
using RogueTrader.OriginalData;

namespace RogueTrader.Client;

/// <summary>
/// Help display only (RT-F371): shows the archived <c>rules.txt</c> verbatim, via
/// <see cref="RulesHelp.Format"/>, only after <see cref="OriginalRulesHelp.Load"/> has hash-verified the
/// caller-supplied file. The path comes from env <see cref="EnvVar"/> unless an explicit path is given.
/// With no path set the view shows <see cref="NotSuppliedText"/>; on an integrity failure it shows
/// <see cref="IntegrityFailureText"/> and no rules content. No rule is restated, parsed or enforced here.
/// </summary>
public partial class RulesHelpView : CanvasLayer
{
    public const string EnvVar = "RT_ROGUE_RULES_TXT";
    public const string NotSuppliedText = "original rules.txt not supplied";
    public const string IntegrityFailureText = "original rules.txt failed its integrity check.";

    private string? _path;
    private bool _fromEnvironment;
    private Label? _text;

    /// <summary>The text currently shown (formatted rules, or one of the explicit fallback texts).</summary>
    public string DisplayedText { get; private set; } = NotSuppliedText;

    /// <summary>Alias for <see cref="DisplayedText"/>.</summary>
    public string DisplayText => DisplayedText;

    public RulesHelpView(string? path = null)
    {
        _path = path;
        _fromEnvironment = path is null;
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
        var title = new Label { Text = "RULES", MouseFilter = Control.MouseFilterEnum.Ignore };
        title.Position = new Vector2(28, 16);
        title.AddThemeFontSizeOverride("font_size", 23);
        title.AddThemeColorOverride("font_color", new Color("d2dce1"));
        root.AddChild(title);
        var scroll = new ScrollContainer { Name = "RulesHelp_scroll", Position = new Vector2(28, 56), Size = new Vector2(900, 640) };
        root.AddChild(scroll);
        _text = new Label { Name = "RulesHelp_text", MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _text.AddThemeFontSizeOverride("font_size", 15);
        _text.AddThemeColorOverride("font_color", new Color("d2dce1"));
        _text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(_text);
        Refresh();
    }

    /// <summary>Shows the rules from <paramref name="path"/>; null or empty shows the not-supplied text.</summary>
    public void Show(string? path)
    {
        _path = path;
        _fromEnvironment = false;
        Refresh();
    }

    /// <summary>Loads <paramref name="path"/> through the hash-guarded reader and displays it.</summary>
    public void ShowFromFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        Show(path);
    }

    /// <summary>Explicit state when no caller-supplied rules.txt was provided.</summary>
    public void ShowNotSupplied()
    {
        _path = null;
        _fromEnvironment = false;
        Refresh();
    }

    private void Refresh()
    {
        var path = _fromEnvironment ? System.Environment.GetEnvironmentVariable(EnvVar) : _path;
        string text;
        if (string.IsNullOrEmpty(path))
        {
            text = NotSuppliedText;
        }
        else
        {
            try
            {
                text = RulesHelp.Format(OriginalRulesHelp.Load(path));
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
