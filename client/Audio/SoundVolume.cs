using Godot;

namespace RogueTrader.Client;

/// <summary>The sound volume of this computer, 0 to 100, kept beside the key bindings (NEW). It never leaves the client.</summary>
public static class SoundVolume
{
    public const string SettingsPath = "user://sound.cfg";
    public const int Default = 70;

    public static int Percent { get; private set; } = Default;

    public static void Initialize()
    {
        var settings = new ConfigFile();
        Apply(settings.Load(SettingsPath) == Error.Ok ? settings.GetValue("sound", "volume", Default).AsInt32() : Default);
    }

    public static void Set(int percent)
    {
        Apply(percent);
        var settings = new ConfigFile();
        settings.SetValue("sound", "volume", Percent);
        if (settings.Save(SettingsPath) != Error.Ok) GD.PushWarning("Could not save the sound volume.");
    }

    private static void Apply(int percent)
    {
        Percent = Math.Clamp(percent, 0, 100);
        var master = AudioServer.GetBusIndex("Master");
        AudioServer.SetBusMute(master, Percent == 0);
        AudioServer.SetBusVolumeDb(master, Mathf.LinearToDb(Math.Max(Percent, 1) / 100f));
    }
}
