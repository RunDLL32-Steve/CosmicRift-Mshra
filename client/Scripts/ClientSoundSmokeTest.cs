using System.Buffers.Binary;
using System.Text;
using Godot;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.Client;

/// <summary>
/// Checks the sound playback with short generated tones, so it runs where the original sounds are not staged. It flies its own
/// world and puts the player's saved volume back.
/// </summary>
public sealed class ClientSoundSmokeTest(Node parent, FlightHud hud, GameCatalog catalog)
{
    public bool Run()
    {
        var saved = Godot.FileAccess.FileExists(SoundVolume.SettingsPath) ? Godot.FileAccess.GetFileAsString(SoundVolume.SettingsPath) : null;
        FlightSounds? player = null;
        try
        {
            var weapon = catalog.Weapon.Id;
            var hull = catalog.Ship.Id;
            var sounds = Generated(weapon, hull);
            Require(sounds.LoopOf(sounds.ForShip(hull)!.Thrust!).LoopEnd == 22050, "A looped sound must repeat over its whole length.");
            player = new FlightSounds(sounds);
            parent.AddChild(player);
            var world = new WorldSimulation(catalog);
            var fire = new ShipInput(1, 1, true);
            for (var tick = 0; tick < 60; tick++)
            {
                world.Tick(fire);
                player.AfterTick(world, fire);
            }
            Require(world.ShotsFired > 2, "The sound check must fire more shots than may sound at once.");
            Require(player.Started == 2 && player.Playing == 2, $"A sound must stop at its original limit of 2 at once, got {player.Started}.");
            Require(player.ThrustPlaying && player.RotatePlaying, "The engine must sound while thrusting and turning.");
            world.Tick(default);
            player.AfterTick(world, default);
            Require(!player.ThrustPlaying && !player.RotatePlaying, "The engine must fall silent when the keys are released.");
            world.Tick(fire);
            player.AfterTick(world, fire);
            player.StopEngine();
            Require(!player.ThrustPlaying, "The engine must fall silent while the world stands still.");
            var place = new OriginalSounds.Place { X = 100, Y = 200, Width = 20, Height = 140 };
            Require(place.Contains(new(110, 270)) && !place.Contains(new(111, 200)) && !place.Contains(new(100, 271)), "A sound area is its centre and size.");

            var slider = hud.FindChildren("SoundVolume", "HSlider", true, false).Cast<HSlider>().Single();
            slider.Value = 0;
            Require(SoundVolume.Percent == 0 && AudioServer.IsBusMute(AudioServer.GetBusIndex("Master")), "The volume slider at 0 must switch the sound off.");
            slider.Value = 40;
            SoundVolume.Initialize();
            Require(SoundVolume.Percent == 40 && !AudioServer.IsBusMute(AudioServer.GetBusIndex("Master")), "The chosen volume must be saved.");
            GD.Print("SOUND_SMOKE_PASS: original limits, engine loops, sound areas and the saved volume verified.");
            return true;
        }
        catch (Exception exception)
        {
            GD.PushError($"SOUND_SMOKE_FAILED: {exception.Message}");
            return false;
        }
        finally
        {
            player?.QueueFree();
            if (saved is null) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(SoundVolume.SettingsPath));
            else
            {
                using var file = Godot.FileAccess.Open(SoundVolume.SettingsPath, Godot.FileAccess.ModeFlags.Write);
                file?.StoreString(saved);
            }
            SoundVolume.Initialize();
        }
    }

    /// <summary>One tone for the weapon, at most twice at once, and one for the ship's engine.</summary>
    internal static OriginalSounds Generated(string weapon, string hull)
    {
        const string shot = """{"file":"a/shot.snd","maxSimultaneous":2}""", hum = """{"file":"a/hum.snd","maxSimultaneous":0}""";
        var json = "{\"schemaVersion\":1,\"canonicalCommit\":\"" + OriginalSounds.CanonicalCommit + "\",\"files\":{\"a/shot.snd\":\"\",\"a/hum.snd\":\"\"},"
            + "\"items\":{\"" + weapon + "\":{\"fire\":" + shot + "}},\"ships\":{\"" + hull + "\":{\"thrust\":" + hum + ",\"rotate\":" + hum + "}}}";
        return OriginalSounds.Parse(json, _ => Tone(22050));
    }

    /// <summary>One second of a quiet 8-bit tone at <paramref name="rate"/> samples a second.</summary>
    private static byte[] Tone(int rate)
    {
        var wav = new byte[44 + rate];
        Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4), 36 + rate);
        Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(wav, 8);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16), 16);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(20), 1);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(22), 1);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(24), rate);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(28), rate);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(32), 1);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(34), 8);
        Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(40), rate);
        for (var i = 0; i < rate; i++) wav[44 + i] = (byte)(128 + (i / 25 % 2 == 0 ? 8 : -8));
        return wav;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
