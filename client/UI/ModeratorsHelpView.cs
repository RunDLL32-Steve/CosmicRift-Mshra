using Godot;
using RogueTrader.OriginalData;

namespace RogueTrader.Client;

/// <summary>
/// Minimal Moderators help (RT-F372). Displays the archived mods.txt only after
/// <see cref="OriginalModeratorsHelp.Load"/> verifies its pinned provenance from the caller-supplied
/// path in RT_ROGUE_MODS_TXT. With no value it shows the not-supplied state; on
/// <see cref="AssetIntegrityException"/> it shows an integrity-failure state instead of any text.
/// The roster is historical (June 21, 2010) and is never presented as current.
/// </summary>
public partial class ModeratorsHelpView : CanvasLayer
{
    public const string EnvVar = "RT_ROGUE_MODS_TXT";
    public const string NotSuppliedText = "original mods.txt not supplied";
    public const string IntegrityFailurePrefix = "original mods.txt integrity check failed";

    public event Action? CloseRequested;

    private Label _body = null!;

    /// <summary>The text currently displayed: the formatted verified help, or one of the two explicit failure states.</summary>
    public string DisplayedText => _body?.Text ?? "";

    public ModeratorsHelpView()
    {
        Layer = 21;
    }

    public override void _Ready()
    {
        var root = new Control();
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var background = new ColorRect { Color = new Color("070b10"), MouseFilter = Control.MouseFilterEnum.Stop };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(background);

        var title = MakeLabel("MODERATORS  /  ARCHIVED mods.txt", 23);
        title.Position = new Vector2(28, 16);
        root.AddChild(title);

        var note = MakeLabel("Archived roster as of June 21, 2010 - not a current operational roster.", 13);
        note.Position = new Vector2(28, 47);
        note.Modulate = new Color("97adb8");
        root.AddChild(note);

        var close = new Button { Text = "CLOSE  /  ESC", Name = "ModeratorsHelp_close", CustomMinimumSize = new Vector2(160, 33), Position = new Vector2(28, 73) };
        close.Pressed += () => CloseRequested?.Invoke();
        root.AddChild(close);

        var scroll = new ScrollContainer { Name = "ModeratorsHelp_scroll", Position = new Vector2(28, 120), Size = new Vector2(900, 520) };
        root.AddChild(scroll);
        _body = new Label { Name = "ModeratorsHelp_body", AutowrapMode = TextServer.AutowrapMode.WordSmart, Size = new Vector2(880, 0) };
        _body.AddThemeFontSizeOverride("font_size", 14);
        _body.AddThemeColorOverride("font_color", new Color("d2dce1"));
        scroll.AddChild(_body);

        LoadFromEnvironment();
    }

    /// <summary>Reloads from RT_ROGUE_MODS_TXT into the three display states.</summary>
    public void LoadFromEnvironment()
    {
        var path = System.Environment.GetEnvironmentVariable(EnvVar);
        if (string.IsNullOrEmpty(path))
        {
            _body.Text = NotSuppliedText;
            return;
        }
        try
        {
            _body.Text = ModeratorsHelp.Format(OriginalModeratorsHelp.Load(path));
        }
        catch (AssetIntegrityException exception)
        {
            _body.Text = $"{IntegrityFailurePrefix}: {exception.Message}";
        }
    }

    private static Label MakeLabel(string text, int size)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color("d2dce1"));
        return label;
    }
}
