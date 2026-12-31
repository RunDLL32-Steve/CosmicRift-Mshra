using Godot;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.Client;

/// <summary>Native-input and controls regression fixture; preserves the user's saved bindings.</summary>
public sealed class ClientInputSmokeTest(
    GameCatalog catalog, FlightHud hud, SectorMapOverlay sectorMap, Func<WorldSimulation> readWorld,
    Func<bool> readPaused, Action resetSector, Func<Task> nextPhysicsFrame)
{
    public async Task<bool> RunAsync()
    {
        const string settingsPath = "user://controls.cfg";
        var originalSettings = Godot.FileAccess.FileExists(settingsPath)
            ? Godot.FileAccess.GetFileAsString(settingsPath) : null;
        var passed = false;
        try
        {
            FlightInput.RestoreDefaults(save: false);
            resetSector();
            var beforeStrafe = readWorld().Player.Velocity;
            var heading = readWorld().Player.Heading;
            SendKey(Key.Q, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Strafe == -1, "Q must strafe left by default.");
            if (catalog.Ship.Physics.StrafeThrust > 0)
            {
                var right = new System.Numerics.Vector2(-MathF.Sin(heading), MathF.Cos(heading));
                RequireInput(System.Numerics.Vector2.Dot(readWorld().Player.Velocity - beforeStrafe, right) < -0.01f,
                    "The default Q binding must accelerate the canonical ship sideways.");
            }
            SendKey(Key.E, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Strafe == 0, "Opposing strafe keys must cancel.");
            SendKey(Key.Q, false);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Strafe == 1, "E must strafe right by default.");
            SendKey(Key.E, false);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Strafe == 0, "Releasing E must stop lateral input.");
            RequireInput(FlightInput.TryRebind("flight_forward", Key.Q) is not null,
                "A default strafe key must be reported as a duplicate binding.");
            SendKey(Key.Q, true);
            RequireInput(FlightInput.TryRebind("flight_strafe_left", Key.Z) is null,
                "Strafe left must be remappable.");
            SendKey(Key.Q, false);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Strafe == 0, "Rebinding while Q is held must release its cached action.");
            SendKey(Key.Z, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Strafe == -1, "The new strafe binding must capture native input.");
            SendKey(Key.Z, false);
            var legacySettings = new ConfigFile();
            legacySettings.SetValue("controls", "flight_forward", ((long)Key.Q).ToString());
            legacySettings.SetValue("controls", "flight_reverse", ((long)Key.E).ToString());
            RequireInput(legacySettings.Save(settingsPath) == Error.Ok, "Legacy control fixture must save.");
            FlightInput.Initialize();
            RequireInput(FlightInput.Display("flight_forward") == "Q" && FlightInput.Display("flight_strafe_left") == ""
                && FlightInput.Display("flight_reverse") == "E" && FlightInput.Display("flight_strafe_right") == "",
                "Saved legacy Q/E bindings must win and leave the new strafe actions unbound.");
            legacySettings.SetValue("controls", "flight_strafe_left", ((long)Key.Z).ToString());
            legacySettings.SetValue("controls", "flight_strafe_right", "");
            RequireInput(legacySettings.Save(settingsPath) == Error.Ok, "Explicit strafe fixture must save.");
            FlightInput.Initialize();
            RequireInput(FlightInput.Display("flight_strafe_left") == "Z" && FlightInput.Display("flight_strafe_right") == "",
                "Reload must keep the saved strafe key and the explicitly unbound action.");
            FlightInput.RestoreDefaults(save: false);
            SendKey(Key.W, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 1, "The original held W key must produce thrust.");
            RequireInput(readWorld().Player.Velocity.Length() > 0, "Native keyboard input must reach the gameplay bridge.");
            SendKey(Key.Escape, true);
            SendKey(Key.Escape, false);
            await nextPhysicsFrame();
            RequireInput(readPaused() && hud.ControlsVisible, "Escape must pause and show the controls menu.");
            var viewport = hud.GetViewport().GetVisibleRect();
            foreach (var button in hud.FindChildren("*", "Button", true, false).Cast<Button>()
                .Where(button => button.Name == "Quit" // the binding buttons scroll
                    || button.Name == "RestoreDefaultBindings" || button.Name == "ReloadProfile"))
            {
                var rect = button.GetGlobalRect();
                RequireInput(rect.Position.X >= viewport.Position.X && rect.End.X <= viewport.End.X
                    && rect.Position.Y >= viewport.Position.Y && rect.End.Y <= viewport.End.Y,
                    $"Controls menu button {button.Name} must fit inside the 1280×720 viewport.");
            }
            var hint = hud.FindChildren("ControlHint", "Label", true, false).Cast<Label>().Single();
            var hintPanel = hud.FindChildren("ControlHintPanel", "PanelContainer", true, false).Cast<PanelContainer>().Single();
            RequireInput(hintPanel.GetGlobalRect().Encloses(hint.GetGlobalRect())
                && hint.AutowrapMode != TextServer.AutowrapMode.Off,
                "The flight-control HUD hint must wrap inside its panel.");
            var pausedTick = readWorld().TickNumber;
            await nextPhysicsFrame();
            await nextPhysicsFrame();
            RequireInput(readWorld().TickNumber == pausedTick, "The world must stop advancing while paused.");

            var quitButton = hud.FindChildren("Quit", "Button", true, false).Cast<Button>().Single();
            var menuEnd = quitButton.GlobalPosition.Y + quitButton.Size.Y;
            RequireInput(menuEnd > 0 && menuEnd <= quitButton.GetViewportRect().Size.Y, $"The last button of the pause menu must stay on the screen, got its end at {menuEnd:0} of {quitButton.GetViewportRect().Size.Y:0}.");

            var bindingButton = hud.FindChildren("*", "Button", true, false).Cast<Button>()
                .Single(button => button.HasMeta("binding_action") && button.GetMeta("binding_action").AsString() == "flight_forward");
            bindingButton.EmitSignal(Button.SignalName.Pressed);
            RequireInput(hud.IsCapturingKey, "The remapping button must enter key capture.");
            SendKey(Key.T, true);
            await nextPhysicsFrame();
            RequireInput(!hud.IsCapturingKey, "The native replacement key must complete UI key capture.");
            RequireInput(FlightInput.Display("flight_forward") == "T", "The remapping UI must bind forward thrust to T.");
            SendKey(Key.W, false);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 0, "Hold W, pause, rebind T, release W must not leave cached thrust pressed.");
            SendKey(Key.T, false);
            await nextPhysicsFrame();
            GD.Print("INPUT SMOKE PASS: held-key UI rebinding releases cached action state");

            FlightInput.RestoreDefaults(save: false);
            RequireInput(FlightInput.Display("flight_forward").Contains("W"), "The memory-only reset must change the binding.");
            FlightInput.Initialize();
            RequireInput(FlightInput.Display("flight_forward") == "T", "Saved remapped bindings must survive initialization.");
            SendKey(Key.Escape, true);
            SendKey(Key.Escape, false);
            await nextPhysicsFrame();
            RequireInput(!readPaused() && !hud.ControlsVisible, "Escape must resume and close controls.");
            var resumeTick = readWorld().TickNumber;
            var coastVelocity = readWorld().Player.Velocity;
            var coastWorld = readWorld();
            var coastFlight = coastWorld.Map is { } coastMap
                ? coastWorld.Player.Definition.TerrainFlight(coastMap.TerrainAt(coastWorld.Player.Position)) : null;
            await nextPhysicsFrame();
            RequireInput(readWorld().TickNumber > resumeTick, "The world must resume advancing after pause.");
            // The ship starts in the Cold Harbor SpaceDock, where the original dock friction (F12) slows a coasting ship by a fixed
            // share every tick. Coasting must match that exactly: any phantom thrust, forward, reverse or sideways, shows up.
            var keepPerTick = coastFlight is null ? 1f : WorldSimulation.TerrainSpeedRetainedPerTick(coastFlight);
            var expectedCoast = coastVelocity * MathF.Pow(keepPerTick, readWorld().TickNumber - resumeTick);
            RequireInput(System.Numerics.Vector2.Distance(readWorld().Player.Velocity, expectedCoast) < 0.01f,
                "Resuming after key remapping must coast without phantom acceleration.");
            SendKey(Key.W, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 0, "The removed W binding must no longer produce thrust.");
            SendKey(Key.W, false);
            SendKey(Key.T, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 1 && readWorld().Player.Velocity.Length() > coastVelocity.Length(),
                "The persisted T binding must accelerate the gameplay ship.");
            GD.Print("INPUT SMOKE PASS: persisted remap, pause, resume, and native gameplay input");

            SendKey(Key.Escape, true);
            SendKey(Key.Escape, false);
            await nextPhysicsFrame();
            var defaultsButton = hud.FindChildren("RestoreDefaultBindings", "Button", true, false).Cast<Button>().Single();
            defaultsButton.EmitSignal(Button.SignalName.Pressed);
            SendKey(Key.T, false);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 0, "Restoring defaults while T is held must release cached thrust.");
            FlightInput.Initialize();
            RequireInput(FlightInput.Display("flight_forward").Contains("W") && FlightInput.Display("flight_forward").Contains("Up"),
                "Restored letter and arrow defaults must persist.");
            SendKey(Key.Up, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 1, "Restored Up key must produce thrust.");
            SendKey(Key.Up, false);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 0, "Releasing restored Up must stop thrust.");
            var oldWorld = readWorld();
            SendKey(Key.R, true);
            SendKey(Key.R, false);
            await nextPhysicsFrame();
            RequireInput(readWorld() != oldWorld && !readPaused() && !hud.ControlsVisible,
                "Native reset must replace the world, resume flight, and close the controls menu.");
            var spawn = catalog.Sector.PlayerSpawn;
            RequireInput(System.Numerics.Vector2.Distance(readWorld().Player.Position, new(spawn.X, spawn.Y)) < 0.01f
                && readWorld().Player.Velocity.Length() < 0.01f && readWorld().DestroyedTargets == 0,
                "Reset must restore a stationary fresh ship and live targets.");
            GD.Print("INPUT SMOKE PASS: held-key default restoration, persisted defaults, and native sector reset");

            // Sector map (M): a display over live flight. It never pauses the world, it zooms, and M or Escape closes it.
            RequireInput(sectorMap.Available, "The Rogue sector must have a map to open.");
            Tap(Key.M);
            await nextPhysicsFrame();
            RequireInput(sectorMap.Visible && !readPaused() && !hud.ControlsVisible, "M must open the sector map without pausing.");
            var mapStart = readWorld().Player.Position;
            var mapTick = readWorld().TickNumber;
            SendKey(Key.W, true);
            await nextPhysicsFrame();
            await nextPhysicsFrame();
            SendKey(Key.W, false);
            RequireInput(readWorld().TickNumber > mapTick && readWorld().Player.Position != mapStart,
                "The ship must keep flying, and the world ticking, under the open map.");
            RequireInput(Mathf.IsEqualApprox(sectorMap.Zoom, 1) && sectorMap.FollowsShip, "The map must open on the whole sector, following the ship.");
            Tap(Key.Equal);
            Tap(Key.Equal);
            RequireInput(sectorMap.Zoom > 1.5f, "+ must zoom the map in.");
            Tap(Key.Minus);
            RequireInput(sectorMap.Zoom is > 1.1f and < 1.5f, "- must zoom the map out by one step.");
            for (var i = 0; i < 40; i++) Tap(Key.Equal);
            var closest = sectorMap.Zoom;
            Tap(Key.Equal);
            RequireInput(Mathf.IsEqualApprox(sectorMap.Zoom, closest), "Zooming in must stop at the closest zoom.");
            for (var i = 0; i < 40; i++) Tap(Key.Minus);
            RequireInput(Mathf.IsEqualApprox(sectorMap.Zoom, 1), "Zooming out must stop at the whole map.");
            // A zoom key bound to a flight action keeps flying the ship under the map (review R1-1).
            RequireInput(FlightInput.TryRebind("flight_forward", Key.Pageup) is null, "PageUp must be bindable to forward thrust.");
            SendKey(Key.Pageup, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 1 && Mathf.IsEqualApprox(sectorMap.Zoom, 1),
                "A key bound to forward thrust must thrust under the map and not zoom it.");
            SendKey(Key.Pageup, false);
            FlightInput.RestoreDefaults(save: false);
            await nextPhysicsFrame();
            Tap(Key.Escape);
            await nextPhysicsFrame();
            RequireInput(!sectorMap.Visible && !readPaused() && !hud.ControlsVisible, "Escape must close the map, not pause.");
            Tap(Key.M);
            Tap(Key.M);
            await nextPhysicsFrame();
            RequireInput(!sectorMap.Visible, "M must close the open map again.");
            GD.Print("INPUT SMOKE PASS: sector map opens on M over live flight, zooms in and out within limits, closes on M and Escape");
            // Legacy controls.cfg migration (review R1-1): a saved forward=J / fire=K keeps J / K; the new hyperdrive actions never share them.
            WriteLegacyControls(Key.J, Key.K);
            FlightInput.Initialize();
            RequireInput(FlightInput.Display("flight_forward") == "J" && FlightInput.Display("flight_fire") == "K", "Saved J / K bindings must load unchanged.");
            RequireInput(FlightInput.Display(FlightInput.HyperJumpAction) == "" && FlightInput.Display(FlightInput.HyperRecallAction) == "",
                "Hyper actions whose default keys are saved elsewhere must end unbound.");
            SendKey(Key.J, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Thrust == 1 && !Input.IsActionPressed(FlightInput.HyperJumpAction), "J must only thrust.");
            SendKey(Key.J, false);
            SendKey(Key.K, true);
            await nextPhysicsFrame();
            RequireInput(FlightInput.Capture().Fire && !Input.IsActionPressed(FlightInput.HyperRecallAction), "K must only fire.");
            SendKey(Key.K, false);
            await nextPhysicsFrame();
            FlightInput.Initialize();
            RequireInput(FlightInput.Display(FlightInput.HyperJumpAction) == "" && FlightInput.Display("flight_forward") == "J",
                "An explicitly unbound hyper action must stay unbound on the next load.");
            RequireInput(FlightInput.TryRebind(FlightInput.HyperJumpAction, Key.U) is null, "An unbound hyper action must be bindable to a free key.");
            FlightInput.Initialize();
            RequireInput(FlightInput.Display(FlightInput.HyperJumpAction) == "U" && FlightInput.Display(FlightInput.HyperRecallAction) == "",
                "A new non-conflicting binding must persist.");
            WriteLegacyControls(Key.Q, Key.Space);
            FlightInput.Initialize();
            RequireInput(FlightInput.Display(FlightInput.HyperJumpAction) == "J" && FlightInput.Display(FlightInput.HyperRecallAction) == "K",
                "Without a conflict the new default hyper keys must apply.");
            GD.Print("INPUT SMOKE PASS: legacy controls.cfg migration keeps saved J / K and unbinds conflicting hyper actions");
            passed = true;
        }
        catch (Exception exception)
        {
            GD.PushError($"CLIENT_INPUT_SMOKE_FAILED: {exception.Message}");
        }
        finally
        {
            foreach (var key in new[] { Key.W, Key.T, Key.E, Key.Z, Key.Q, Key.Up, Key.Escape, Key.R, Key.M, Key.Equal, Key.Minus, Key.Pageup, Key.J, Key.K }) SendKey(key, false);
            try
            {
                if (originalSettings is not null)
                {
                    using var settingsFile = Godot.FileAccess.Open(settingsPath, Godot.FileAccess.ModeFlags.Write);
                    if (settingsFile is null) throw new InvalidOperationException("Could not restore pre-test control settings.");
                    settingsFile.StoreString(originalSettings);
                }
                else if (Godot.FileAccess.FileExists(settingsPath))
                {
                    if (DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(settingsPath)) != Error.Ok)
                        throw new InvalidOperationException("Could not remove temporary input-test settings.");
                }
                FlightInput.Initialize();
                resetSector();
            }
            catch (Exception exception)
            {
                GD.PushError($"CLIENT_INPUT_SMOKE_FAILED: {exception.Message}");
                passed = false;
            }
        }
        if (passed) GD.Print("CLIENT_INPUT_SMOKE_PASS: native key rebinding, cached action release, settings reload, defaults, pause/resume, reset and the sector map verified.");
        return passed;
    }
    /// <summary>Writes a pre-RT-F054 controls.cfg: only the old actions, at their defaults except forward and fire.</summary>
    private static void WriteLegacyControls(Key forward, Key fire)
    {
        var legacy = new ConfigFile();
        foreach (var binding in FlightInput.Bindings.Where(b => b.Action is not (FlightInput.HyperJumpAction or FlightInput.HyperRecallAction or FlightInput.MapAction
            or FlightInput.BuildAction or FlightInput.NextKitAction)))
        {
            var keys = binding.Action == "flight_forward" ? [forward] : binding.Action == "flight_fire" ? [fire] : binding.Defaults;
            legacy.SetValue("controls", binding.Action, string.Join(',', keys.Select(key => ((long)key).ToString())));
        }
        if (legacy.Save("user://controls.cfg") != Error.Ok) throw new InvalidOperationException("Could not write the legacy controls fixture.");
    }

    private static void Tap(Key key)
    {
        SendKey(key, true);
        SendKey(key, false);
    }

    private static void SendKey(Key key, bool pressed)
    {
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
        Input.FlushBufferedEvents();
    }

    private static void RequireInput(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}


