using Godot;
using RogueTrader.Simulation;

namespace RogueTrader.Client;

/// <summary>
/// Checks that the running game plays the sounds and draws the trails: generated ones are put into the client, which then flies
/// through its own physics step on native keys. The game gets its own sounds and pictures back afterwards.
/// </summary>
public sealed class ClientEffectsSmokeTest(GameClient client, Func<WorldSimulation> readWorld, Action resetSector, Func<Task> nextPhysicsFrame)
{
    public async Task<bool> RunAsync()
    {
        resetSector();
        var hull = readWorld().Player.Definition.Id;
        var weapon = readWorld().Catalog.Weapon.Id;
        var sounds = new FlightSounds(ClientSoundSmokeTest.Generated(weapon, hull));
        var shots = new ShotEffects(ClientShotArtSmokeTest.Generated(weapon, hull));
        client.AddChild(sounds);
        var before = client.SwapEffects(sounds, shots);
        try
        {
            SendKey(Key.W, true);
            await Frames(8);
            Require(sounds.ThrustPlaying, "The running game must sound the engine while W is held.");
            Require(shots.Trails > 0, "The running game must leave an engine trail while W is held.");

            Tap(Key.Escape);
            await Frames(2);
            Require(client.Paused && !sounds.ThrustPlaying, "Pausing the game must silence the engine.");
            Tap(Key.Escape);
            await Frames(2);
            Require(!client.Paused && sounds.ThrustPlaying, "The engine must sound again after the pause.");
            SendKey(Key.W, false);

            resetSector();
            SendKey(Key.W, true);
            await Frames(2);
            Require(sounds.ThrustPlaying, "The engine must sound in the new sector.");
            Tap(Key.F);
            await Frames(2);
            Require(client.StationVisible && !sounds.ThrustPlaying, "Docking must silence the engine.");
            SendKey(Key.W, false);
            Tap(Key.Escape);
            await Frames(2);
            Require(!client.StationVisible, "Escape must undock.");

            var target = readWorld().Targets[0].Position;
            var pilot = readWorld().Player;
            readWorld().RestorePlayer(target + new System.Numerics.Vector2(0, 280), pilot.Heading, pilot.Hull);
            var fired = readWorld().ShotsFired;
            var started = sounds.Started;
            SendKey(Key.Space, true);
            for (var frame = 0; frame < 60 && readWorld().ShotsFired == fired; frame++) await nextPhysicsFrame();
            SendKey(Key.Space, false);
            Require(readWorld().ShotsFired > fired && sounds.Started > started, "A shot fired in the running game must be heard.");
            GD.Print("EFFECTS_SMOKE_PASS: the running game sounds the engine and shots, leaves trails, and is silent while paused or docked.");
            return true;
        }
        catch (Exception exception)
        {
            GD.PushError($"EFFECTS_SMOKE_FAILED: {exception.Message}");
            return false;
        }
        finally
        {
            SendKey(Key.W, false);
            SendKey(Key.Space, false);
            client.SwapEffects(before.Sounds, before.Shots);
            sounds.QueueFree();
        }
    }

    private async Task Frames(int count)
    {
        for (var frame = 0; frame < count; frame++) await nextPhysicsFrame();
    }

    private static void Tap(Key key)
    {
        SendKey(key, true);
        SendKey(key, false);
    }

    private static void SendKey(Key key, bool pressed)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
        Input.FlushBufferedEvents();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
