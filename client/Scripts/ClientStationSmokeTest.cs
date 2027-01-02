using Godot;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.Client;

/// <summary>
/// Queue M8 acceptance fixture: drives the real HUD, Trading Outpost screen and pause menu through native input and button
/// signals and checks every displayed value against the authoritative profile the services return, then reloads and reopens
/// the save folder and checks wallet, cargo, upgrades, hull and position. Runs against an isolated smoke save folder.
/// </summary>
public sealed class ClientStationSmokeTest(GameClient client, FlightHud hud, Func<WorldSimulation> readWorld, Action resetSector, Func<Task> nextPhysicsFrame)
{
    /// <summary>The Weapons page of the home store.</summary>
    private const int WeaponsTab = 6;

    public async Task<bool> RunAsync()
    {
        try
        {
            var session = client.Session ?? throw new InvalidOperationException($"Profile did not open: {client.ProfileStatus}");
            var station = session.Station;
            var profile = session.Profile!;
            Require(profile.Wallet == station.StartingWallet && profile.Inventory.Count == 0,
                "A fresh smoke profile must start with the station's starting wallet and an empty hold.");
            await nextPhysicsFrame();
            Require(hud.CreditsText == $"CREDITS  {profile.Wallet:N0}", $"HUD credits '{hud.CreditsText}' must match the profile wallet {profile.Wallet}.");
            GD.Print("STATION SMOKE PASS: new profile created and the HUD shows the authoritative wallet");

            // In-space pickup, first with a simulated save failure (the cargo must stay in the hold), then committed.
            resetSector();
            var spawn = readWorld().Catalog.Sector.PlayerSpawn;
            var pile = station.Collectibles.First(p => Math.Abs(p.X - spawn.X) < 1 && p.Y < spawn.Y); // straight ahead of the spawn
            client.SimulatePickupSaveFailure();
            SendKey(Key.W, true);
            for (var frame = 0; frame < 240 && readWorld().Cargo.Quantity(pile.ItemId) == 0; frame++)
                await nextPhysicsFrame();
            SendKey(Key.W, false);
            Require(readWorld().Cargo.Quantity(pile.ItemId) == pile.Quantity && session.Profile!.Inventory.GetValueOrDefault(pile.ItemId) == 0,
                "While saving is unavailable the collected cargo must stay in the hold, uncommitted.");
            client.ClearPickupSaveFailure();
            await RewardsSaved();
            Require(session.Profile!.Inventory.GetValueOrDefault(pile.ItemId) == pile.Quantity,
                $"Once saving works the {pile.Quantity} collected {pile.ItemId} must be committed to the profile.");
            await nextPhysicsFrame();
            Require(hud.CargoText.Contains($"x{pile.Quantity}"), $"HUD cargo '{hud.CargoText}' must list the committed pickup.");
            GD.Print("STATION SMOKE PASS: pickup survives a failed save and is then committed and shown on the HUD");

            // Kill reward (queue M7 slice): from the practice range centre the ship faces target_alpha, so holding fire destroys it.
            resetSector();
            Require(readWorld().Collectibles.All(p => p.Id != pile.Id), "A sector reset must not refill a collected pile.");
            Teleport(readWorld().Targets[0].Position + new System.Numerics.Vector2(0, 280));
            var walletBeforeKill = session.Profile!.Wallet;
            SendKey(Key.Space, true);
            for (var frame = 0; frame < 900 && readWorld().Kills.Count == 0; frame++)
                await nextPhysicsFrame();
            SendKey(Key.Space, false);
            Require(readWorld().Kills.Count == 1, "Holding fire from the range centre must destroy the practice target ahead.");
            await RewardsSaved();
            var reward = session.KillReward.Credits;
            Require(reward > 0 && session.Profile!.Wallet == walletBeforeKill + reward && client.PendingKillRewards == 0,
                $"The kill must pay {reward} credits into the saved profile, got wallet {session.Profile!.Wallet} from {walletBeforeKill}.");
            var replay = await session.GrantKillRewardAsync(client.SectorInstanceId, readWorld().Kills[0]);
            Require(replay is { Status: TransactionStatus.Applied, IsReplay: true } && session.Profile!.Wallet == walletBeforeKill + reward,
                "Replaying the same kill must be recognised as a duplicate and pay nothing.");
            await nextPhysicsFrame();
            Require(hud.NoticeText.Contains($"+{reward:N0} credits") && hud.CreditsText == $"CREDITS  {session.Profile.Wallet:N0}",
                $"The HUD must show the kill reward and the new wallet, got '{hud.NoticeText}' / '{hud.CreditsText}'.");
            GD.Print($"STATION SMOKE PASS: destroying a target paid {reward} credits once; the replayed kill was a duplicate");

            // A sector reset must not bring the destroyed target back early (targets respawn only as a group, on a timer).
            var killedTarget = readWorld().Kills[0].TargetId;
            var instanceBeforeReset = client.SectorInstanceId;
            var worldBeforeReset = client.WorldInstanceId;
            var damaged = readWorld().Player.Definition.Defense.MaximumHull - 15;
            readWorld().RestorePlayer(readWorld().Player.Position, readWorld().Player.Heading, damaged);
            resetSector();
            await nextPhysicsFrame();
            Require(client.WorldInstanceId != worldBeforeReset,
                "A reset that keeps the sector instance must still start a new world id, so pickup ids never repeat (review R1-1).");
            Require(readWorld().Targets.Single(t => t.Id == killedTarget).IsDestroyed && client.SectorInstanceId == instanceBeforeReset,
                "A sector reset must keep destroyed targets down and keep the sector instance, so the kill cannot pay again.");
            Require(session.Profile!.Wallet == walletBeforeKill + reward, "A sector reset must not pay any kill again.");
            Require(Math.Abs(readWorld().Player.Hull - damaged) < 0.01f && session.Profile.Ship is { } resetShip && Math.Abs(resetShip.Hull - damaged) < 0.01f,
                $"A sector reset must keep the ship's hull damage (Steve, Nov 3 2026), got {readWorld().Player.Hull}.");
            readWorld().RestorePlayer(readWorld().Player.Position, readWorld().Player.Heading, readWorld().Player.Definition.Defense.MaximumHull);
            GD.Print("STATION SMOKE PASS: a sector reset keeps the destroyed target down, keeps hull damage and pays nothing again");

            // Owned ships (Steve, Nov 3 2026): the picker offers the owned hull, the world waits while it is open, and choosing
            // the active ship keeps it exactly where it is.
            var activeHull = session.Profile!.ShipHullId ?? throw new InvalidOperationException("A new profile must fly its starter hull.");
            Require(session.Profile.OwnedShips.Keys.SequenceEqual(new[] { activeHull }) && client.ActiveHullId == activeHull,
                "A new profile must own exactly its starter hull and fly it.");
            readWorld().DamagePlayer(5);
            client.ShowShipPicker();
            var pickerTick = readWorld().TickNumber;
            var pickerWorld = client.WorldInstanceId;
            await nextPhysicsFrame();
            Require(client.ShipPickerVisible && client.Picker.OfferedHulls.SequenceEqual(new[] { activeHull }) && readWorld().TickNumber == pickerTick,
                "The ship picker must list the owned hull and hold the world still while it is open.");
            Require(client.Picker.Press(activeHull) && !client.ShipPickerVisible && client.WorldInstanceId == pickerWorld,
                "Choosing the ship already flown must close the picker and keep the same world.");
            var damagedHull = readWorld().Player.Definition.Defense.MaximumHull - 5;
            Require(Math.Abs(readWorld().Player.Hull - damagedHull) < 0.01f
                && session.Profile!.Ship is { } pickedShip && Math.Abs(pickedShip.Hull - damagedHull) < 0.01f,
                $"Picking a damaged ship must not repair it for free (Steve, Nov 4 2026), got {readWorld().Player.Hull}.");
            readWorld().RestorePlayer(readWorld().Player.Position, readWorld().Player.Heading, readWorld().Player.Definition.Defense.MaximumHull);
            GD.Print("STATION SMOKE PASS: the ship picker lists the owned hull, pauses the world and flies the chosen ship with its saved hull");

            // Mining (queue M7 slice): fly onto an original Tellerium spawn's pile while saving fails, reload, then let it save.
            resetSector();
            await nextPhysicsFrame();
            var refinery = station.Refinery ?? throw new InvalidOperationException("The shipped station must carry the refinery.");
            var recipe = refinery.Recipes.Single(r => r.InputItemId == "2003");
            var mineral = readWorld().Collectibles.FirstOrDefault(p => p.ItemId == "2003" && p.Id.StartsWith(WorldSimulation.MineralPilePrefix, StringComparison.Ordinal))
                ?? throw new InvalidOperationException("A fresh sector must hold a Tellerium pile from an original mineral spawn.");
            client.SimulatePickupSaveFailure();
            var pickupsBefore = readWorld().Pickups.Count;
            Teleport(mineral.Position);
            for (var frame = 0; frame < 30 && readWorld().Pickups.Count == pickupsBefore; frame++) await nextPhysicsFrame();
            // At full map size a clump spreads over its 350-pixel box, so visit the rest of this spawn's clump as a pilot would.
            var clump = mineral.Id[..(mineral.Id.LastIndexOf(':') + 1)];
            foreach (var rest in readWorld().Collectibles.Where(p => p.Id.StartsWith(clump, StringComparison.Ordinal)).Select(p => p.Position).ToArray())
            {
                Teleport(rest);
                await nextPhysicsFrame();
            }
            // Piles are 1 unit and lie close together, so the ship may sweep up several Tellerium piles at once; count them all.
            var mined = readWorld().Pickups.Skip(pickupsBefore).Where(p => p.IsMineral && p.ItemId == "2003").Sum(p => p.Quantity);
            Require(readWorld().Pickups.Skip(pickupsBefore).Any(p => p.PileId == mineral.Id), "The ship must have collected the Tellerium pile it was sent to.");
            var savedOre = session.Profile!.Inventory.GetValueOrDefault("2003");
            Require(mined > 0 && readWorld().Cargo.Quantity("2003") == savedOre + mined && client.PendingPickups > 0,
                $"The mined Tellerium must be in the hold but not yet saved (mined {mined}, pending {client.PendingPickups}).");
            client.ReloadProfile();
            Require(readWorld().Cargo.Quantity("2003") == savedOre + mined && client.PendingPickups > 0,
                "A reload must keep unsaved pickups queued and in the hold.");
            client.ClearPickupSaveFailure();
            await RewardsSaved();
            Require(session.Profile!.Inventory.GetValueOrDefault("2003") == savedOre + mined && client.PendingPickups == 0,
                $"Once saving works the {mined} mined Tellerium must be saved exactly once.");
            var minedPickup = readWorld().Pickups.Skip(pickupsBefore).First(p => p.PileId == mineral.Id);
            Require((await session.GrantPickupAsync(client.WorldInstanceId, minedPickup)).IsReplay,
                "Granting the same pickup again must be recognised as a duplicate.");
            await nextPhysicsFrame();
            Require(hud.NoticeText.Contains("Mined") && hud.NoticeText.Contains("Tellerium"), $"The HUD must report the mined ore, got '{hud.NoticeText}'.");
            GD.Print($"STATION SMOKE PASS: mined {mined} Tellerium from an original spawn; it survived a failed save and a reload and was saved once");

            // Refine it at the refinery (F docks there; only the Refinery page is offered).
            Teleport(new System.Numerics.Vector2(refinery.X, refinery.Y));
            await nextPhysicsFrame();
            SendKey(Key.F, true);
            SendKey(Key.F, false);
            await nextPhysicsFrame();
            Require(client.AtRefinery && client.Station.RefineryMode && client.Station.TitleText == refinery.Name.ToUpperInvariant(),
                "F at the refinery must open the refinery page.");
            Press($"refineall:{recipe.Id}");
            // The original Refine Tellerium takes Time 150 x 10 ms: nothing changes until the order is delivered.
            Require(session.RefineOrders.Count == 1 && session.Profile!.Inventory.GetValueOrDefault("2003") == savedOre + mined,
                "A Tellerium order must wait its 1.5 s before the ore is refined.");
            for (var frame = 0; frame < 600 && session.RefineOrders.Count > 0; frame++) await nextPhysicsFrame();
            Require(session.RefineOrders.Count == 0, "The Tellerium order must be delivered after its refining time.");
            await nextPhysicsFrame();
            var refinedUnits = session.Profile!.Inventory.GetValueOrDefault(recipe.OutputItemId);
            Require(refinedUnits == savedOre + mined && !session.Profile.Inventory.ContainsKey("2003") && readWorld().Cargo.Quantity(recipe.OutputItemId) == refinedUnits,
                $"Refine all must turn the {savedOre + mined} Tellerium into Refined Tellerium in profile and hold.");
            SendKey(Key.Escape, true);
            SendKey(Key.Escape, false);
            await nextPhysicsFrame();
            Require(!client.StationVisible, "Escape must undock from the refinery.");
            GD.Print($"STATION SMOKE PASS: refined {refinedUnits} Tellerium into {station.NameOf(recipe.OutputItemId)} at the {refinery.Name}");

            // Goods sell only at the original Trading Posts (Steve, Nov 4 2026): fly to the first one and dock with the native key.
            resetSector();
            Require(readWorld().Cargo.Quantity(pile.ItemId) == pile.Quantity, "A sector reset must rebuild the hold from the saved profile.");
            var post = station.SitesOffering(SiteServices.Trade)[0];
            await DockAt(post);
            var dockedTick = readWorld().TickNumber;
            await nextPhysicsFrame();
            Require(readWorld().TickNumber == dockedTick, "The world must not advance while docked.");

            var trade = station.Trades.Single(t => t.InputItemId == pile.ItemId);
            var walletBeforeTrade = session.Profile!.Wallet; // after the kill reward above
            Require(trade.Duration == TimeSpan.Zero, "The original Trade Wreckage is instant (Time 0).");
            Press($"sellall:{pile.ItemId}");
            Require(session.TradeOrders.Count == 0 && session.Profile!.Inventory.GetValueOrDefault(pile.ItemId) == 0 && readWorld().Cargo.Quantity(pile.ItemId) == 0,
                "Trade all must hand the whole input stack in.");
            Require(session.Profile.Wallet == walletBeforeTrade + pile.Quantity * trade.CreditsPerUnit, "The recipe must pay its credits per unit.");
            Require(client.Station.CreditsText == $"CREDITS  {session.Profile.Wallet:N0}", "The station screen must show the saved wallet.");
            GD.Print($"STATION SMOKE PASS: {trade.Name} paid {pile.Quantity * trade.CreditsPerUnit} credits into the saved profile");
            var refinedTrade = station.Trades.Single(t => t.InputItemId == recipe.OutputItemId);
            var walletBeforeRefined = session.Profile.Wallet;
            Press($"sellall:{recipe.OutputItemId}");
            // The original Trade Tellerium takes Time 150 x 10 ms: nothing is paid until the order is delivered.
            Require(session.TradeOrders.Count == 1 && session.Profile!.Wallet == walletBeforeRefined,
                "A Refined Tellerium trade must wait its 1.5 s before it pays.");
            for (var frame = 0; frame < 600 && session.TradeOrders.Count > 0; frame++) await nextPhysicsFrame();
            Require(session.TradeOrders.Count == 0, "The Refined Tellerium trade must be delivered after its trading time.");
            await nextPhysicsFrame();
            Require(session.Profile!.Wallet == walletBeforeRefined + refinedUnits * refinedTrade.CreditsPerUnit && !session.Profile.Inventory.ContainsKey(recipe.OutputItemId),
                "Trading the refined ore must pay its recipe value per unit.");
            GD.Print($"STATION SMOKE PASS: {refinedTrade.Name} paid {refinedUnits * refinedTrade.CreditsPerUnit} credits for the refined ore at {post.Name}");
            await Undock();

            // Repairs are sold only at the Repair Docks.
            var repairDock = station.SitesOffering(SiteServices.Repair)[0];
            await DockAt(repairDock);

            // Repairs: refused at full hull without a charge, applied when damaged.
            var repair = station.Repairs[0];
            Require(FindAction($"repair:{repair.Id}").Disabled, "REPAIR must be disabled at full hull.");
            var beforeRefusal = session.Profile;
            Press($"repair:{repair.Id}");
            Require(ReferenceEquals(beforeRefusal, session.Profile), "A repair at full hull must not charge or save anything.");
            Require(client.Station.StatusText.Contains("nothing was charged"), $"The refusal must be explained, got '{client.Station.StatusText}'.");
            var player = readWorld().Player;
            readWorld().RestorePlayer(player.Position, player.Heading, player.Definition.Defense.MaximumHull - 20);
            var walletBefore = session.Profile!.Wallet;
            Press($"repair:{repair.Id}");
            // The original 'Repair 5 Hull Points' takes Time 150 x 10 ms: nothing is charged or restored until it is delivered.
            Require(session.RepairOrders.Count == 1 && session.Profile!.Wallet == walletBefore && FindAction($"repair:{repair.Id}").Disabled,
                "A repair must wait its 1.5 s before it is charged, and the dock takes one repair at a time.");
            for (var frame = 0; frame < 600 && session.RepairOrders.Count > 0; frame++) await nextPhysicsFrame();
            Require(session.RepairOrders.Count == 0, "The repair must be delivered after its repair time.");
            await nextPhysicsFrame();
            Require(repair.Price == 10 && repair.HullPoints == 5, "The first Repair Dock service is the original 'Repair 5 Hull Points' for 10 credits.");
            Require(session.Profile!.Wallet == walletBefore - repair.Price, "A repair on a damaged ship must debit its price.");
            Require(Math.Abs(readWorld().Player.Hull - (player.Definition.Defense.MaximumHull - 20 + repair.HullPoints)) < 0.01f,
                "The repair must restore its original amount of hull.");
            var removeArmor = station.Repairs.Single(r => r.RemovesUpgrade);
            Require(FindAction($"repair:{removeArmor.Id}").Disabled, "Remove Armor must be disabled with no armour fitted.");
            // Full Repair: 500 credits back to a full hull (Steve, Nov 4 2026); NEW and instant, the original dock does not sell it.
            var fullRepair = station.Repairs.Single(r => r.Name == "Full Repair");
            readWorld().RestorePlayer(player.Position, player.Heading, 1);
            walletBefore = session.Profile!.Wallet;
            Press($"repair:{fullRepair.Id}");
            Require(fullRepair.Price == 500 && session.Profile!.Wallet == walletBefore - 500
                && Math.Abs(readWorld().Player.Hull - player.Definition.Defense.MaximumHull) < 0.01f,
                $"Full Repair must cost 500 credits and restore a full hull, got wallet {session.Profile.Wallet} and hull {readWorld().Player.Hull}.");
            GD.Print($"STATION SMOKE PASS: repair refused without charge at full hull and applied when damaged at {repairDock.Name}; Full Repair costs 500 for a full hull");

            // The 60-second dock rule (CFG MaxTimeAllowed=60 on the Repair Docks): an open station screen is activity and keeps
            // the clock at zero (Steve, Nov 17 2026); once undocked, a warning comes at 30 s still, and past 60 s the pilot is sent
            // to spectator mode and must choose a ship to enter again, through the team's entry warp, with the hull damage kept. The world's
            // own real-time path stands in for the minutes that pass.
            readWorld().RestorePlayer(readWorld().Player.Position, readWorld().Player.Heading, player.Definition.Defense.MaximumHull - 20);
            Require(readWorld().DockTimeLimitSecondsHere == 60, $"{repairDock.Name} must limit a still ship to 60 s, got {readWorld().DockTimeLimitSecondsHere}.");
            readWorld().ElapseWithoutTicking(59 * WorldSimulation.TickRate);
            await nextPhysicsFrame();
            readWorld().ElapseWithoutTicking(59 * WorldSimulation.TickRate);
            await nextPhysicsFrame();
            Require(client.StationVisible && !readWorld().PlayerIsSpectator && readWorld().PlayerStillTicks <= 1,
                $"An open station screen must keep the dock clock at zero, got {readWorld().PlayerStillTicks} ticks still.");
            await Undock();
            readWorld().ElapseWithoutTicking(30 * WorldSimulation.TickRate);
            await nextPhysicsFrame();
            Require(hud.NoticeText.StartsWith("WARNING! Staying in this location for another 30 seconds", StringComparison.Ordinal) && !readWorld().PlayerIsSpectator,
                $"30 s still at the Repair Dock must warn the pilot, got '{hud.NoticeText}'.");
            await DockAt(repairDock); // docking again restarts the clock
            await Undock();
            readWorld().ElapseWithoutTicking(59 * WorldSimulation.TickRate);
            await nextPhysicsFrame();
            Require(!readWorld().PlayerIsSpectator, "Docking again must restart the dock clock.");
            readWorld().ElapseWithoutTicking(2 * WorldSimulation.TickRate);
            await nextPhysicsFrame();
            Require(readWorld().PlayerIsSpectator && client.ShipPickerVisible && !client.StationVisible,
                "Past 60 s still at the Repair Dock the pilot must be in spectator mode with the ship picker open.");
            // Entering again goes through the team's entry warp group (RT-F052), drawn once and saved, so a relaunch agrees with the picker.
            var entryMap = readWorld().Map!;
            bool InEntryWarp(float x, float y) => entryMap.WarpFields.Any(w => w.WarpGroup == entryMap.InitialEntryWarpGroup
                && w.Mode == WarpFieldMode.SpecificTeam && w.ModeParameter == client.Team!.Index
                && Math.Abs(x - w.X) <= w.Width / 2f + 1 && Math.Abs(y - w.Y) <= w.Height / 2f + 1);
            var entry = session.Profile!.Ship!;
            Require(InEntryWarp(entry.X, entry.Y),
                $"A pilot sent to spectator mode must be saved at an entry warp of the team, so a relaunch cannot put the ship back in the dock, got ({entry.X}, {entry.Y}).");
            Require(client.Picker.Press(activeHull) && !client.ShipPickerVisible && !readWorld().PlayerIsSpectator
                && Math.Abs(readWorld().Player.Position.X - entry.X) < 0.01f && Math.Abs(readWorld().Player.Position.Y - entry.Y) < 0.01f
                && Math.Abs(readWorld().Player.Hull - (player.Definition.Defense.MaximumHull - 20)) < 0.01f,
                $"Choosing a ship must bring the pilot back at the saved entry warp with the hull kept, got {readWorld().Player.Position} hull {readWorld().Player.Hull}.");
            GD.Print($"STATION SMOKE PASS: the open station screen held the dock clock at zero; 30 s still at {repairDock.Name} warned, 60 s sent the pilot to spectator mode, and choosing a ship entered again through the team's entry warp with the hull damage kept");
            readWorld().RestorePlayer(readWorld().Player.Position, readWorld().Player.Heading, player.Definition.Defense.MaximumHull);
            await DockAt(repairDock);
            await Undock();

            // Upgrades, hulls and the hangar are at the team's home store: Cold Harbor, where the first pilot spawns.
            Require(client.Team is { Index: 0, Name: "Cold Harbor" }, $"The first pilot must join Cold Harbor, got '{client.Team?.Name}'.");
            resetSector();
            SendKey(Key.F, true);
            SendKey(Key.F, false);
            await nextPhysicsFrame();
            Require(client.StationVisible && client.DockedSite?.StationId == station.StationId && client.Station.Service == SiteServices.Store
                && client.Station.TitleText == station.Name.ToUpperInvariant(),
                $"F at the Cold Harbor spawn must open its store, got '{client.Station.TitleText}'.");

            // Upgrades: original price, provisional effect applied to the flying ship, ownership saved.
            var baseSpeed = readWorld().Player.Definition.Hyper!.MaximumSpeed;
            var upgrade = station.Upgrades.Where(u => u.Price <= session.Profile.Wallet && u.Effect.HyperMaximumSpeed > 0).OrderBy(u => u.Price).First();
            var hullBeforeUpgrade = readWorld().Player.Hull;
            var worldBeforeUpgrade = readWorld();
            var pilesBeforeUpgrade = worldBeforeUpgrade.Collectibles.Select(p => p.Id).ToArray();
            Press($"upgrade:{upgrade.Id}");
            Require(session.Profile!.Upgrades.Contains(upgrade.Id), "Upgrade purchase must persist ownership.");
            Require(readWorld().Player.Definition.Hyper!.MaximumSpeed > baseSpeed, $"{upgrade.Name} must raise the Shift boost top speed.");
            Require(Math.Abs(readWorld().Player.Hull - hullBeforeUpgrade) < 0.01f, "Installing an upgrade must keep the ship's hull.");
            Require(FindAction($"upgrade:{upgrade.Id}").Text == "ACTIVE", "An owned upgrade must be shown as active.");
            Require(ReferenceEquals(worldBeforeUpgrade, readWorld()) && readWorld().Collectibles.Select(p => p.Id).SequenceEqual(pilesBeforeUpgrade),
                "Installing an upgrade must change the ship in place, not rebuild the world or respawn piles.");
            // Key-action upgrades have no numeric stat bonus, but must remain available in the real store.
            foreach (var (id, kind) in new[] { (WarpAbility.BeaconId, WarpAbility.BeaconKind),
                         (WarpAbility.ControlledId, WarpAbility.ControlledKind), (WarpAbility.GateId, WarpAbility.GateKind) })
            {
                var keyAction = station.Upgrades.Single(u => u.Id == id);
                Require(keyAction.Effect.WarpAbility == kind && keyAction.Effect != UpgradeEffect.None,
                    $"{keyAction.Name} must grant its key action.");
                Require(session.UpgradeRefusal(id) == RejectionReason.None && !FindAction($"upgrade:{id}").Disabled,
                    $"{keyAction.Name} must be offered in the store.");
            }
            foreach (var noEffect in station.Upgrades.Where(u => u.Effect == UpgradeEffect.None))
            {
                Require(FindAction($"upgrade:{noEffect.Id}").Disabled, "An upgrade with no effect must not be offered.");
                beforeRefusal = session.Profile;
                Press($"upgrade:{noEffect.Id}");
                Require(ReferenceEquals(beforeRefusal, session.Profile), "An upgrade with no effect must not be charged.");
            }
            var unaffordable = station.Upgrades.First(u => u.Price > session.Profile.Wallet && session.UpgradeRefusal(u.Id) == RejectionReason.None);
            beforeRefusal = session.Profile;
            Press($"upgrade:{unaffordable.Id}");
            Require(ReferenceEquals(beforeRefusal, session.Profile), "A refused purchase must change nothing.");
            Require(client.Station.StatusText.Contains("not enough credits"), $"The refusal must be explained, got '{client.Station.StatusText}'.");
            GD.Print($"STATION SMOKE PASS: {upgrade.Name} bought at its original price and its effect applied; unaffordable purchase refused");

            // Resale (RT-F049): the installed module sells back for its raw ITM f[15], leaves the profile and stops applying.
            var walletBeforeSale = session.Profile!.Wallet;
            Require(upgrade.Sell is not null && !FindAction($"sellupgrade:{upgrade.Id}").Disabled, "An installed module with a resale price must offer SELL.");
            Press($"sellupgrade:{upgrade.Id}");
            Require(!session.Profile!.Upgrades.Contains(upgrade.Id) && session.Profile.Wallet == walletBeforeSale + upgrade.Sell!.Value,
                $"Selling {upgrade.Name} must pay its resale price and remove it, got wallet {session.Profile.Wallet}.");
            Require(readWorld().Player.Definition.Hyper!.MaximumSpeed == baseSpeed && FindAction($"sellupgrade:{upgrade.Id}").Disabled,
                "A sold upgrade must stop applying and its SELL must close.");
            GD.Print($"STATION SMOKE PASS: {upgrade.Name} sold back for {upgrade.Sell!.Value:N0} credits");
            // Weapons page: the hull's own gun is fitted; an affordable better gun is bought, saved and fired by the ship being flown.
            var ownGun = readWorld().Player.Weapon;
            var gun = station.Weapons.Where(w => w.HeldCategory == WeaponFitting.GunSlot && w.AmmoItemId is null && session.UpgradeRefusal(w.Id) == RejectionReason.None).OrderBy(w => w.Price).First();
            var otherRaceGun = station.Weapons.First(w => !w.Hulls.Contains(session.Profile!.ShipHullId!));
            Require(FindAction($"weapon:{ownGun.Id}").Text == "FITTED" && FindAction($"weapon:{otherRaceGun.Id}").Disabled,
                "The Weapons page must show the ship's own gun as fitted and close another race's gun.");
            for (var wave = 0; session.Profile!.Wallet < gun.Price; wave++)
                Require((await session.GrantKillRewardAsync("smoke-weapon", new TargetKill("smoke", WorldSimulation.PlayerShipId, 0, wave)))?.Status == TransactionStatus.Applied,
                    "The smoke credits must be saved before the gun is bought.");
            walletBefore = session.Profile.Wallet;
            Press($"weapon:{gun.Id}");
            Require(session.Profile!.Wallet == walletBefore - gun.Price && session.Profile.Upgrades.Contains(gun.Id) && readWorld().Player.Weapon.Id == gun.Id
                && ReferenceEquals(worldBeforeUpgrade, readWorld()) && FindAction($"weapon:{gun.Id}").Text == "FITTED" && FindAction($"weapon:{ownGun.Id}").Disabled,
                $"Buying the {gun.Name} must charge {gun.Price} once and fit it in place, got wallet {session.Profile.Wallet} and gun {readWorld().Player.Weapon.Name}.");
            GD.Print($"STATION SMOKE PASS: the {gun.Name} bought for {gun.Price:N0} credits replaced the {ownGun.Name} on the ship being flown");
            var bomb = station.Weapons.Where(w => w.HeldCategory == WeaponFitting.BombSlot && session.UpgradeRefusal(w.Id) == RejectionReason.None).OrderBy(w => w.Price).First();
            for (var wave = 1000; session.Profile!.Wallet < bomb.Price + 1_000; wave++) // the rest pays for the mines below
                Require((await session.GrantKillRewardAsync("smoke-weapon", new TargetKill("smoke", WorldSimulation.PlayerShipId, 0, wave)))?.Status == TransactionStatus.Applied,
                    "The smoke credits must be saved before the bomb projector is bought.");
            Press($"weapon:{bomb.Id}");
            Require(readWorld().Player.Bomb?.Id == bomb.Id && readWorld().Player.Weapon.Id == gun.Id && FindAction($"weapon:{bomb.Id}").Text == "FITTED",
                $"Buying the {bomb.Name} must fill the bomb slot and leave the gun, got '{client.Station.StatusText}'.");
            // A gun that needs ammunition waits until its rounds are aboard; selling the better gun makes room for it.
            var ammoGun = station.Weapons.First(w => w.AmmoItemId is not null && w.Hulls.Contains(session.Profile!.ShipHullId!));
            var rounds = station.Ammunition.Single(a => a.Id == ammoGun.AmmoItemId);
            for (var wave = 2000; session.Profile!.Wallet < ammoGun.Price + 1_000; wave++)
                Require((await session.GrantKillRewardAsync("smoke-weapon", new TargetKill("smoke", WorldSimulation.PlayerShipId, 0, wave)))?.Status == TransactionStatus.Applied,
                    "The smoke credits must be saved before the ammunition gun is bought.");
            Press($"sellupgrade:{gun.Id}");
            Press($"weapon:{ammoGun.Id}");
            Require(session.Profile!.Upgrades.Contains(ammoGun.Id) && !session.Profile.Upgrades.Contains(gun.Id) && readWorld().Player.Weapon.Id == ownGun.Id
                && FindAction($"weapon:{ammoGun.Id}").Text == "NO AMMO", $"The {ammoGun.Name} must wait for its {rounds.Name}, got '{client.Station.StatusText}'.");
            Press($"ammo:{rounds.Id}");
            Require(session.Profile!.Inventory.GetValueOrDefault(rounds.Id) == 50 && readWorld().Cargo.Quantity(rounds.Id) == 50 && readWorld().Player.Weapon.Id == ammoGun.Id,
                $"50 {rounds.Name} must be loaded and fit the {ammoGun.Name}, got {session.Profile.Inventory.GetValueOrDefault(rounds.Id)}.");
            GD.Print($"STATION SMOKE PASS: the {bomb.Name} bought for {bomb.Price:N0} credits fills the bomb slot beside the {gun.Name}");

            // Ship Hulls page: the twelve original exchanges at their original price, open only to a pilot of the same race.
            var hulls = station.Ships ?? throw new InvalidOperationException("The shipped station must sell the original hulls.");
            var active = session.Profile!.ShipHullId!;
            var sameRace = hulls.First(h => h.HullId != active && h.RequiresOneOf!.Contains(active));
            var otherRace = hulls.First(h => !h.RequiresOneOf!.Any(session.Profile.OwnedShips.ContainsKey));
            Require(hulls.Count == 12 && FindAction($"ship:{active}").Disabled && FindAction($"ship:{otherRace.HullId}").Disabled
                && !FindAction($"ship:{sameRace.HullId}").Disabled,
                "The Ship Hulls page must list 12 hulls, mark the owned one and close hulls of another race.");
            beforeRefusal = session.Profile;
            Press($"ship:{sameRace.HullId}");
            Require(sameRace.Price > beforeRefusal.Wallet && ReferenceEquals(beforeRefusal, session.Profile) && client.Station.StatusText.Contains("not enough credits"),
                $"An unaffordable hull must be refused and change nothing, got '{client.Station.StatusText}'.");
            GD.Print($"STATION SMOKE PASS: the Ship Hulls page sells the original hulls at {sameRace.Price:N0} credits to a same-race pilot only");
            var flying = FindAction($"hangar:{active}");
            Require(flying.Disabled && flying.Text == "FLYING", "The Hangar must list the ship being flown as FLYING.");
            GD.Print("STATION SMOKE PASS: the Hangar at Cold Harbor lists the owned ships (switching is covered by the unit tests)");

            // Space mines (RT-F038): the Plasma Mine sells at the home store for its original price.
            var munition = station.Munitions[0];
            var walletBeforeMines = session.Profile!.Wallet;
            Press($"munition:{munition.Id}");
            Press($"munition:{munition.Id}");
            Require(session.Profile!.Inventory.GetValueOrDefault(munition.Id) == 2 && session.Profile.Wallet == walletBeforeMines - 2 * munition.Buy
                && readWorld().Cargo.Quantity(munition.Id) == 2,
                $"Two {munition.Name}s must be bought for {2 * munition.Buy} credits and loaded, got {session.Profile.Inventory.GetValueOrDefault(munition.Id)}.");

            SendKey(Key.Escape, true);
            SendKey(Key.Escape, false);
            await nextPhysicsFrame();
            Require(!client.StationVisible && !client.Paused, "Escape must undock without pausing.");

            // No mine is laid in a safe zone (RT-F065); Tab outside one lays it where the ship is, and the profile is charged once,
            // through the saved pickup queue.
            var minesBefore = readWorld().MinesLaid;
            if (readWorld().PlayerInSafeZone)
            {
                SendKey(Key.Tab, true);
                for (var frame = 0; frame < 5; frame++) await nextPhysicsFrame();
                SendKey(Key.Tab, false);
                Require(readWorld().MinesLaid == minesBefore && readWorld().Cargo.Quantity(munition.Id) == 2, "No mine may be laid in a safe zone.");
            }
            var map = readWorld().Map!;
            var open = Enumerable.Range(1, 400).SelectMany(step => new[] { new System.Numerics.Vector2(0, step * 16), new System.Numerics.Vector2(step * 16, 0),
                    new System.Numerics.Vector2(0, -step * 16), new System.Numerics.Vector2(-step * 16, 0) })
                .Select(offset => readWorld().Player.Position + offset)
                .First(at => !map.IsBlocked(at) && !map.IsSafeAt(at) && station.DockedAt(at.X, at.Y) is null);
            readWorld().RestorePlayer(open, readWorld().Player.Heading, readWorld().Player.Hull);
            // Rounds leave the hold with each shot and the saved profile within a second.
            var shotsBefore = readWorld().ShotsFired;
            SendKey(Key.Space, true);
            for (var frame = 0; frame < 30 && readWorld().ShotsFired < shotsBefore + 2; frame++) await nextPhysicsFrame();
            SendKey(Key.Space, false);
            var fired = (int)(readWorld().ShotsFired - shotsBefore);
            for (var frame = 0; frame < 180 && (session.Profile!.Inventory.GetValueOrDefault(rounds.Id) != 50 - fired || client.PendingPickups > 0); frame++) await nextPhysicsFrame();
            Require(fired >= 2 && readWorld().Cargo.Quantity(rounds.Id) == 50 - fired && session.Profile!.Inventory.GetValueOrDefault(rounds.Id) == 50 - fired,
                $"{fired} shots must use {fired} {rounds.Name} once, got {readWorld().Cargo.Quantity(rounds.Id)} aboard and {session.Profile!.Inventory.GetValueOrDefault(rounds.Id)} saved.");
            Require(hud.TelemetryText.Contains($"{ammoGun.Name} x{50 - fired}"), $"The HUD must show the rounds left, got '{hud.TelemetryText}'.");
            GD.Print($"STATION SMOKE PASS: the {ammoGun.Name} fired {fired} {rounds.Name}; the use was saved once and shown on the HUD");

            // A round fired in the last second is owed too: neither rebuilding the hold nor relaunching may give it back.
            foreach (var (what, act) in new (string, Action)[] { ("a profile reload", client.ReloadProfile), ("a relaunch", client.ReopenProfileFromDisk) })
            {
                var aboard = readWorld().Cargo.Quantity(rounds.Id);
                shotsBefore = readWorld().ShotsFired;
                SendKey(Key.Space, true);
                for (var frame = 0; frame < 60 && readWorld().ShotsFired == shotsBefore; frame++) await nextPhysicsFrame();
                SendKey(Key.Space, false);
                fired = (int)(readWorld().ShotsFired - shotsBefore);
                Require(fired > 0 && readWorld().UnrecordedAmmo.Count > 0, $"A shot must still be unrecorded before {what}, got {fired} fired.");
                act();
                session = client.Session!;
                Require(readWorld().Cargo.Quantity(rounds.Id) == aboard - fired, $"After {what} the hold must have {aboard - fired} {rounds.Name}, got {readWorld().Cargo.Quantity(rounds.Id)}.");
                for (var frame = 0; frame < 180 && client.PendingPickups > 0; frame++) await nextPhysicsFrame();
                Require(session.Profile!.Inventory.GetValueOrDefault(rounds.Id) == aboard - fired, $"After {what} {aboard - fired} {rounds.Name} must be saved, got {session.Profile.Inventory.GetValueOrDefault(rounds.Id)}.");
                readWorld().RestorePlayer(open, readWorld().Player.Heading, readWorld().Player.Hull);
            }
            minesBefore = readWorld().MinesLaid;
            GD.Print($"STATION SMOKE PASS: a {rounds.Name} fired just before a profile reload or a relaunch stays used");
            SendKey(Key.Tab, true);
            for (var frame = 0; frame < 10 && readWorld().MinesLaid == minesBefore; frame++) await nextPhysicsFrame();
            SendKey(Key.Tab, false);
            for (var frame = 0; frame < 30 && client.PendingPickups > 0; frame++) await nextPhysicsFrame();
            Require(readWorld().MinesLaid == minesBefore + 1 && readWorld().Mines.Count == 1 && readWorld().Cargo.Quantity(munition.Id) == 1
                && session.Profile!.Inventory.GetValueOrDefault(munition.Id) == 1 && session.Profile.Ledger[^1].Kind == TransactionKind.UseItems,
                $"Tab must lay one {munition.Name} and save its use, got {readWorld().MinesLaid - minesBefore} laid, {session.Profile!.Inventory.GetValueOrDefault(munition.Id)} held.");
            for (var frame = 0; frame < 30 && !hud.TelemetryText.Contains($"{munition.Name} x1"); frame++) await nextPhysicsFrame(); // the HUD draws on its own frames
            Require(hud.TelemetryText.Contains($"{munition.Name} x1"), $"The HUD must show the mines left, got '{hud.TelemetryText}'.");
            GD.Print($"STATION SMOKE PASS: {munition.Name} bought at {munition.Buy} credits at {station.Name}, laid with Tab and its use saved once");

            // RT-F055: a Trading Post kit from the store is used with Home, and the outpost it builds trades and builds satellites.
            var kit = station.Structures.First(s => s.Buy > 0);
            var product = kit.Products[0];
            var satelliteKit = station.Structures.Single(s => s.Id == product.OutputItemId);
            for (var wave = 3000; session.Profile!.Wallet < kit.Buy + product.Cost; wave++)
                Require((await session.GrantKillRewardAsync("smoke-weapon", new TargetKill("smoke", WorldSimulation.PlayerShipId, 0, wave)))?.Status == TransactionStatus.Applied,
                    "The smoke credits must be saved before the Trading Post kit is bought.");
            await DockAt(station.SitesOffering(SiteServices.Store).First(s => s.StationId == station.StationId));
            Press($"kit:{kit.Id}");
            Require(session.Profile!.Inventory.GetValueOrDefault(kit.Id) == 1 && FindAction($"kit:{kit.Id}").Disabled, $"The store must sell one {kit.Name}, got '{client.Station.StatusText}'.");
            await Undock();
            readWorld().RestorePlayer(open, readWorld().Player.Heading, readWorld().Player.Hull);
            await nextPhysicsFrame();
            await nextPhysicsFrame();
            Require(hud.TelemetryText.Contains($"{kit.Name} x1"), $"The HUD must show the kit held, got '{hud.TelemetryText}'.");
            Tap(Key.M);
            await nextPhysicsFrame();
            Tap(Key.Home);
            Require(!readWorld().BuiltStructures.Any(), "Home must only centre the sector map while it is open.");
            Tap(Key.M);
            await nextPhysicsFrame();
            Tap(Key.Home);
            for (var frame = 0; frame < 60 && client.PendingPickups > 0; frame++) await nextPhysicsFrame();
            Require(readWorld().BuiltStructures.Count() == 1 && !session.Profile!.Inventory.ContainsKey(kit.Id) && readWorld().Cargo.Quantity(kit.Id) == 0,
                $"Home must build the {kit.Structure.Kind.Name} and use up the kit once, got '{hud.NoticeText}'.");
            await DockAt(session.BuiltSites.Single());
            Require(FindAction($"product:{product.Id}").Disabled, "A product must wait for its Alloy.");
            await session.GrantPickupAsync("smoke-structure", new CargoPickup(1, "smoke-alloy", product.InputItemId, product.InputQuantity, 0));
            await Undock();
            client.ReloadProfile();
            await DockAt(session.BuiltSites.Single());
            walletBefore = session.Profile!.Wallet;
            Press($"product:{product.Id}");
            Require(session.Profile!.Wallet == walletBefore - product.Cost && session.Profile.Inventory.GetValueOrDefault(satelliteKit.Id) == 1 && !session.Profile.Inventory.ContainsKey(product.InputItemId),
                $"{product.Name} must take {product.InputQuantity} Alloy and {product.Cost} credits, got '{client.Station.StatusText}'.");
            await Undock();
            for (var frame = 0; frame < 40; frame++) await nextPhysicsFrame();
            Tap(Key.Home);
            for (var frame = 0; frame < 60 && client.PendingPickups > 0; frame++) await nextPhysicsFrame();
            Require(readWorld().BuiltStructures.Count() == 2, $"Home must build the {satelliteKit.Name}, got '{hud.NoticeText}'.");
            client.ReopenProfileFromDisk();
            session = client.Session!;
            await nextPhysicsFrame();
            Require(readWorld().BuiltStructures.Count() == 2 && session.BuiltSites.Count == 1 && !session.Profile!.Inventory.ContainsKey(satelliteKit.Id),
                "A relaunch must keep both structures and must not give the kits back.");
            GD.Print($"STATION SMOKE PASS: a {kit.Name} kit bought for {kit.Buy:N0} credits built a {kit.Structure.Kind.Name} with Home; it built a {satelliteKit.Name}, and both stand after a relaunch");
            // A Micro Refinery built on the spot at the outpost shares its range: the station screen must reach both.
            var refineryKit = station.Structures.Single(s => s.Service == SiteServices.Refine);
            Require((await session.GrantPickupAsync("smoke-refinery", new CargoPickup(1, "smoke-kit", refineryKit.Id, 1, 0))).Status == TransactionStatus.Applied, "The Micro Refinery kit must fit the hold.");
            client.ReloadProfile();
            var outpost = session.BuiltSites.Single();
            Teleport(new System.Numerics.Vector2(outpost.X, outpost.Y));
            for (var frame = 0; frame < 40; frame++) await nextPhysicsFrame();
            Tap(Key.Home);
            for (var frame = 0; frame < 60 && client.PendingPickups > 0; frame++) await nextPhysicsFrame();
            Require(session.BuiltSites.Count == 2, $"Home must build the {refineryKit.Name} at the outpost, got '{hud.NoticeText}'.");
            await DockAt(outpost);
            var nextSite = client.Station.FindChildren("StationNextSite", "Button", true, false).Cast<Button>().Single();
            Require(nextSite.Visible, "Two structures in range must both be offered.");
            nextSite.EmitSignal(Button.SignalName.Pressed);
            Require(client.AtRefinery && client.Station.RefineryMode && client.Station.TitleText == refineryKit.Structure.Kind.Name.ToUpperInvariant(), $"The next site must be the Micro Refinery, got '{client.Station.TitleText}'.");
            nextSite.EmitSignal(Button.SignalName.Pressed);
            Require(client.DockedSite?.StationId == outpost.StationId, "The button must come back to the outpost.");
            await Undock();
            GD.Print("STATION SMOKE PASS: a Micro Refinery built at the outpost and the outpost itself are both usable from one dock");

            // A destroyed ship costs 20% of the credits held, saved once, then respawns at the spawn with a full hull, keeping
            // weapons and upgrades; the cargo in the hold leaves the profile and spills into space where the ship died (Steve, Nov 3-4 2026).
            // Load the hold first through the same server grant a pickup uses, so there is cargo to lose.
            var lootResult = await session.GrantPickupAsync("smoke-destruction", new CargoPickup(1, "smoke-loot", pile.ItemId, pile.Quantity, 0));
            Require(lootResult.Status == TransactionStatus.Applied && session.Profile!.Inventory.GetValueOrDefault(pile.ItemId) == pile.Quantity,
                "The smoke cargo grant must be saved before the destruction.");
            var beforeDeath = session.Profile!;
            var worldBeforeDeath = client.WorldInstanceId;
            // Die away from the spawn, so the respawned ship does not sweep its own spilled cargo straight back up.
            var deathPoint = readWorld().Player.Position + new System.Numerics.Vector2(0, 300);
            readWorld().RestorePlayer(deathPoint, readWorld().Player.Heading, readWorld().Player.Hull);
            readWorld().DamagePlayer(float.MaxValue);
            for (var frame = 0; frame < 10 && client.WorldInstanceId == worldBeforeDeath; frame++) await nextPhysicsFrame();
            var penalty = beforeDeath.Wallet / 100 * TransactionProcessor.DestructionPenaltyPercent + beforeDeath.Wallet % 100 * TransactionProcessor.DestructionPenaltyPercent / 100;
            var afterDeath = session.Profile!;
            Require(beforeDeath.Wallet > 0 && afterDeath.Wallet == beforeDeath.Wallet - penalty && afterDeath.Ledger[^1].Kind == TransactionKind.ShipDestroyed,
                $"A destroyed ship must cost {penalty} credits (20% of {beforeDeath.Wallet}), got wallet {afterDeath.Wallet}.");
            // Bought mines are kept (Steve, Nov 3 2026: all purchased items remain); everything else in the hold is lost.
            var lost = beforeDeath.Inventory.Where(i => i.Key != munition.Id && i.Key != rounds.Id).ToDictionary(i => i.Key, i => i.Value);
            var lostUnits = lost.Values.Sum();
            // The hull itself also leaves its original wreck, VEH f[68..69] = 2008 x1 (Wreckage) on every original hull (RT-F043),
            // as its own pile that the pilot who died can never collect (review R1-1), so a death never pays.
            var hullWreck = readWorld().Player.Definition.Wreck;
            var wreck = readWorld().Collectibles.Where(c => c.Id.StartsWith(WorldSimulation.WreckPilePrefix, StringComparison.Ordinal)).ToArray();
            var hullPile = wreck.Where(c => c.DroppedBy is not null).ToArray();
            var cargoPiles = wreck.Where(c => c.DroppedBy is null).ToArray();
            Require(lostUnits > 0 && hullWreck is { ItemId: "2008", Quantity: 1 } && wreck.All(c => c.ExpiresAt is not null)
                && hullPile.Length == 1 && hullPile[0].ItemId == "2008" && hullPile[0].Quantity == 1 && hullPile[0].DroppedFrom is not null
                && !readWorld().CanCollect(hullPile[0])
                && cargoPiles.Sum(c => c.Quantity) == lostUnits && cargoPiles.Select(c => c.ItemId).Order().SequenceEqual(lost.Keys.Order())
                && wreck.All(c => System.Numerics.Vector2.Distance(c.Position, deathPoint) < WorldSimulation.WreckSpreadRadius + 1),
                $"The destroyed ship's {lostUnits} cargo units and its hull's Wreckage must spill into space as expiring piles, got {wreck.Sum(c => c.Quantity)}.");
            Require(afterDeath.Inventory.Count == 2 && afterDeath.Inventory.GetValueOrDefault(munition.Id) == 1 && afterDeath.Inventory.GetValueOrDefault(rounds.Id) == beforeDeath.Inventory[rounds.Id]
                && readWorld().Cargo.Quantity(munition.Id) == 1 && readWorld().Cargo.Quantity(pile.ItemId) == 0 && client.PendingPickups == 0
                && afterDeath.Upgrades.SequenceEqual(beforeDeath.Upgrades)
                && afterDeath.OwnedShips.Keys.SequenceEqual(beforeDeath.OwnedShips.Keys) && !client.DestructionPending,
                "A destroyed ship must lose its cargo and keep its mines, ammunition, upgrades and owned ships.");
            Require(client.WorldInstanceId != worldBeforeDeath && !readWorld().Player.IsDestroyed
                && Math.Abs(readWorld().Player.Hull - readWorld().Player.Definition.Defense.MaximumHull) < 0.01f,
                "A destroyed ship must respawn with a full hull.");
            await nextPhysicsFrame();
            Require(hud.NoticeText.Contains("Ship destroyed") && hud.CreditsText == $"CREDITS  {afterDeath.Wallet:N0}",
                $"The HUD must report the loss and the new wallet, got '{hud.NoticeText}' / '{hud.CreditsText}'.");
            GD.Print($"STATION SMOKE PASS: a destroyed ship cost {penalty:N0} credits (20%) once, dropped its cargo and 1 Wreckage where it died and respawned with its upgrades");

            // Fly a little so the saved position differs from spawn, then save/load.
            SendKey(Key.W, true);
            for (var frame = 0; frame < 20; frame++) await nextPhysicsFrame();
            SendKey(Key.W, false);
            SendKey(Key.Escape, true);
            SendKey(Key.Escape, false);
            await nextPhysicsFrame();
            Require(client.Paused, "Escape must pause (which saves the ship).");
            var beforeExit = session.Profile!;
            var pilesBeforeReload = readWorld().Collectibles.Select(p => p.Id).ToArray();
            var ship = beforeExit.Ship ?? throw new InvalidOperationException("Pausing must save the ship condition.");
            Require(Math.Abs(ship.X - readWorld().Player.Position.X) < 0.01f && Math.Abs(ship.Y - readWorld().Player.Position.Y) < 0.01f
                && Math.Abs(ship.Hull - readWorld().Player.Hull) < 0.01f, "The saved ship condition must match the paused ship.");
            hud.FindChildren("ReloadProfile", "Button", true, false).Cast<Button>().Single().EmitSignal(Button.SignalName.Pressed);
            Require(Same(beforeExit, client.Session!.Profile!), "Reload from the pause menu must return the saved profile unchanged.");
            Require(readWorld().Collectibles.Select(p => p.Id).SequenceEqual(pilesBeforeReload), "A profile reload must not respawn collected piles.");
            SendKey(Key.Escape, true);
            SendKey(Key.Escape, false);
            await nextPhysicsFrame();
            var sectorBeforeExit = readWorld().CaptureSector();
            var instanceBeforeExit = client.SectorInstanceId;
            client.ReopenProfileFromDisk();
            Require(readWorld().Collectibles.Select(p => p.Id).SequenceEqual(sectorBeforeExit.Piles.Select(p => p.Id)) && readWorld().Collectibles.All(p => p.Id != pile.Id),
                "A relaunch must continue the saved sector: no collected pile may come back.");
            Require(client.SectorInstanceId == instanceBeforeExit && readWorld().TargetWave == sectorBeforeExit.TargetWave
                && (sectorBeforeExit.TargetRespawnTicksRemaining is not > 600 || readWorld().Targets.All(t => t.IsDestroyed)),
                "A relaunch must keep the target group, its wave and its sector instance, so no kill can pay again.");
            var reopened = client.Session?.Profile ?? throw new InvalidOperationException($"Reopen failed: {client.ProfileStatus}");
            Require(client.PendingPickups == 0 && client.PendingKillRewards == 0,
                "A reopen must not re-queue pickups or kills that were already saved (review R1-2).");
            Require(Same(beforeExit, reopened), "Reopening the save folder must restore the exact wallet, inventory, upgrades, ship and revision.");
            var restored = readWorld().Player;
            Require(Math.Abs(restored.Position.X - ship.X) < 0.01f && Math.Abs(restored.Position.Y - ship.Y) < 0.01f && Math.Abs(restored.Hull - ship.Hull) < 0.01f,
                "The relaunched ship must be where it was saved, with the saved hull.");
            Require(restored.Definition.Hyper!.MaximumSpeed == baseSpeed && !reopened.Upgrades.Contains(upgrade.Id), "The relaunched ship must stay without the module that was sold back.");
            await nextPhysicsFrame();
            Require(hud.CreditsText == $"CREDITS  {reopened.Wallet:N0}", "The HUD must show the reopened wallet.");
            GD.Print($"STATION SMOKE PASS: reload and reopen restored revision {reopened.Revision}, wallet {reopened.Wallet}, hull {ship.Hull:0} at ({ship.X:0}, {ship.Y:0}), {reopened.Upgrades.Count} upgrade(s)");

            // Review R1-1 of #140: a spectator who enters again in a different owned ship also starts at the entry warp, not where
            // that ship was parked, and keeps the hull damage it was parked with.
            session = client.Session!;
            for (var n = 0; session.Profile!.Wallet < sameRace.Price; n++)
                await session.GrantKillRewardAsync("smoke-second-hull", new TargetKill("smoke", WorldSimulation.PlayerShipId, 0, n));
            Require((await session.BuyShipAsync(sameRace.HullId, station.X, station.Y)).Status == TransactionStatus.Applied, $"The smoke pilot must be able to buy the {sameRace.HullId}.");
            client.ShowShipPicker();
            await nextPhysicsFrame();
            Require(client.Picker.Press(sameRace.HullId) && client.ActiveHullId == sameRace.HullId, "The picker must fly the second owned ship.");
            var parkedAt = open;
            var parkedHull = readWorld().Player.Definition.Defense.MaximumHull - 7;
            readWorld().RestorePlayer(parkedAt, 0, parkedHull);
            client.ShowShipPicker();
            await nextPhysicsFrame();
            Require(client.Picker.Press(active) && client.ActiveHullId == active, "The picker must fly the first ship again and park the second.");
            Teleport(new System.Numerics.Vector2(repairDock.X, repairDock.Y));
            readWorld().ElapseWithoutTicking(61 * WorldSimulation.TickRate);
            await nextPhysicsFrame();
            Require(readWorld().PlayerIsSpectator && client.ShipPickerVisible, "Past 60 s still at the Repair Dock the pilot must be in spectator mode again.");
            var secondEntry = session.Profile!.Ship!;
            Require(InEntryWarp(secondEntry.X, secondEntry.Y), $"The second stay in spectator mode must also be saved at an entry warp of the team, got ({secondEntry.X}, {secondEntry.Y}).");
            Require(client.Picker.Press(sameRace.HullId) && client.ActiveHullId == sameRace.HullId && !readWorld().PlayerIsSpectator && !client.ShipPickerVisible,
                "A spectator must be able to enter again in the other owned ship.");
            Require(System.Numerics.Vector2.Distance(readWorld().Player.Position, new System.Numerics.Vector2(secondEntry.X, secondEntry.Y)) < 0.01f
                && readWorld().Player.Velocity == System.Numerics.Vector2.Zero && readWorld().PlayerStillTicks == 0
                && Math.Abs(readWorld().Player.Hull - parkedHull) < 0.01f,
                $"The other ship must enter at the entry warp at rest with its own hull damage, got {readWorld().Player.Position} hull {readWorld().Player.Hull} (parked at {parkedAt}, hull {parkedHull}).");
            Require(session.Profile!.Ship is { } entered && Math.Abs(entered.X - secondEntry.X) < 0.01f && Math.Abs(entered.Y - secondEntry.Y) < 0.01f,
                "The entry must be saved.");
            GD.Print("STATION SMOKE PASS: a spectator who chose another owned ship entered at the entry warp, not where it was parked, with its hull damage kept");

            // RT-F053 Free Traders: the pause menu's join is checked by the server (store zone, energy), enters deep space, keeps the hull
            // and survives a relaunch. Going back is refused in open deep space (CFG TeamChangeEnabled=0 on terrain 0).
            var hullBeforeJoin = readWorld().Player.Hull;
            Require(client.Team?.Name == "Cold Harbor" && client.FreeTradersTeam == 4, $"The pilot must start on Cold Harbor with Free Traders on offer, got {client.Team?.Name}.");
            Require(client.SwitchTeam(client.FreeTradersTeam), $"Joining Free Traders from the Cold Harbor store zone must work: {hud.NoticeText}");
            var deep = readWorld().Player.Position;
            Require(client.Team?.Name == "Free Traders" && client.Session!.Profile!.ChosenTeam == 4
                && deep.X > 11700 && deep.X < 21800 && deep.Y > 10800 && deep.Y < 20900 // the DeepSpaceWarpA box, 10000 x 10000 around (16784, 15840)
                && Math.Abs(readWorld().Player.Hull - hullBeforeJoin) < 0.01f && !client.Paused,
                $"A Free Trader must be saved on the profile, warped into the DeepSpaceWarpA box and keep its hull, got {client.Team?.Name} at {deep}.");
            // The join saved team, hold wipe and the deep space position in one revision: the profile's ship is already there (no second save).
            var joined = client.Session!.Profile!.Ship!;
            Require(Math.Abs(joined.X - deep.X) < 0.01f && Math.Abs(joined.Y - deep.Y) < 0.01f && Math.Abs(joined.Hull - hullBeforeJoin) < 0.01f,
                $"The saved ship must already be at the deep space entry with its hull, got ({joined.X:0}, {joined.Y:0}) hull {joined.Hull:0}.");
            Require(!client.SwitchTeam(null) && client.Team?.Name == "Free Traders" && client.Session!.Profile!.ChosenTeam == 4,
                "Leaving Free Traders in open deep space must be refused by the server (TeamChangeEnabled=0).");
            client.ReopenProfileFromDisk();
            Require(client.Team?.Name == "Free Traders" && Math.Abs(readWorld().Player.Position.X - deep.X) < 0.01f && Math.Abs(readWorld().Player.Position.Y - deep.Y) < 0.01f,
                "A relaunch must keep the Free Traders team and the saved deep space position.");
            GD.Print($"STATION SMOKE PASS: joined Free Traders from the store zone (server checked), warped to ({deep.X:0}, {deep.Y:0}) in deep space, leaving refused in open space, team kept across a relaunch");
            // RT-F035: a new pilot chooses their first ship, once, from the twelve originals; the choice decides what the stores sell them.
            var secondRoot = Path.Combine(client.ProfileRoot, "second-pilot");
            client.ReopenProfileFromDisk(secondRoot);
            Require(client.Session is null, "A pilot without a save must have no profile before choosing a ship.");
            client.ShowShipPicker();
            await nextPhysicsFrame();
            Require(client.ShipPickerVisible && client.Picker.OfferedHulls.Count == 12, $"A new pilot must be offered the twelve original ships, got {client.Picker.OfferedHulls.Count}.");
            client.ReopenProfileFromDisk();
            Require(client.Session is null, "Leaving before choosing must save no profile.");
            const string rakKir = "2005", moltorMine = "1044", bioMine = "1039";
            Require(client.Picker.Press(rakKir) && !client.ShipPickerVisible && client.ActiveHullId == rakKir, $"Choosing the Rak'Kir must start the pilot in it: {client.Picker.StatusText}");
            var grazi = client.Session!;
            Require(grazi.Profile!.OwnedShips.Keys.SequenceEqual(new[] { rakKir }) && grazi.Profile.Wallet == station.StartingWallet && readWorld().Player.Definition.Id == rakKir
                && readWorld().Player.Hull == readWorld().Player.Definition.Defense.MaximumHull,
                "The new pilot must own only the chosen ship, with the starting wallet and a full hull.");
            Require(grazi.MunitionRefusal(moltorMine) == RejectionReason.None && grazi.MunitionRefusal(bioMine) == RejectionReason.WeaponNotForHull,
                "The stores must sell a Grazi pilot the Moltor Mine and refuse the Bio Mine.");
            client.ReopenProfileFromDisk();
            client.ShowShipPicker();
            await nextPhysicsFrame();
            Require(client.ActiveHullId == rakKir && client.Picker.OfferedHulls.SequenceEqual(new[] { rakKir }), "After a relaunch the pilot must fly the chosen ship and not be offered the choice again.");
            Require(client.Picker.Press(rakKir), "The pilot must be able to fly on.");
            GD.Print("STATION SMOKE PASS: a new pilot chose the Rak'Kir from the twelve original ships, once, and the stores sell them Grazi mines");
            // RT-F035: the pause menu's START OVER deletes the pilot only on the second press of the same ship, and can be called off.
            var graziProfile = client.Session!.Profile!;
            hud.FindChildren("StartOver", "Button", true, false).Cast<Button>().Single().EmitSignal(Button.SignalName.Pressed);
            Require(client.ShipPickerVisible && client.Picker.OfferedHulls.Count == 12, "START OVER must offer the twelve starting ships.");
            Require(client.Picker.Press("2002") && client.ShipPickerVisible && client.Picker.StatusText.Contains("again to confirm") && Same(client.Session!.Profile!, graziProfile),
                $"The first press must only ask, got '{client.Picker.StatusText}'.");
            Tap(Key.Escape);
            await nextPhysicsFrame();
            Require(!client.ShipPickerVisible && client.ActiveHullId == rakKir && Same(client.Session!.Profile!, graziProfile), "Escape must keep the pilot unchanged.");
            Require(client.ShowStartOver() && client.Picker.Press("2002") && client.Picker.Press("2001") && client.ShipPickerVisible && client.ActiveHullId == rakKir,
                "Pressing another ship must ask again, not start over.");
            Require(client.Picker.Press("2001") && !client.ShipPickerVisible && client.ActiveHullId == "2001", $"The second press must start over in the chosen ship: {client.Picker.StatusText}");
            var restarted = client.Session!.Profile!;
            Require(restarted.OwnedShips.Keys.SequenceEqual(new[] { "2001" }) && restarted.Wallet == station.StartingWallet && restarted.Inventory.Count == 0 && restarted.Upgrades.Count == 0
                && readWorld().Player.Definition.Id == "2001" && readWorld().Player.Hull == readWorld().Player.Definition.Defense.MaximumHull,
                "Starting over must leave a new pilot: one ship at full hull, the starting wallet, nothing else.");
            client.ReopenProfileFromDisk();
            Require(client.ActiveHullId == "2001" && client.Session!.Profile!.OwnedShips.Count == 1, "A relaunch must keep the new pilot.");
            GD.Print("STATION SMOKE PASS: start over asked twice, was called off with Escape, then replaced the pilot and survived a relaunch");

            // A launcher bought at the store reaches the missile slot, fires with N and is still fitted after a relaunch (#159 R3-1).
            const string excelsior = "2011", tachyonLauncher = "1006";
            client.ReopenProfileFromDisk(Path.Combine(secondRoot, "missile-pilot"));
            client.ShowShipPicker();
            await nextPhysicsFrame();
            Require(client.Picker.Press(excelsior) && client.ActiveHullId == excelsior, $"Choosing the Excelsior must start the pilot in it: {client.Picker.StatusText}");
            var gunner = client.Session!;
            var launcher = station.Weapons.Single(w => w.Id == tachyonLauncher);
            var rockets = station.Ammunition.Single(a => a.Id == launcher.AmmoItemId);
            for (var wave = 0; gunner.Profile!.Wallet < launcher.Price + rockets.MaxCarried * rockets.Buy; wave++)
                Require((await gunner.GrantKillRewardAsync("smoke-missile", new TargetKill("smoke", WorldSimulation.PlayerShipId, 0, wave)))?.Status == TransactionStatus.Applied,
                    "The smoke credits must be saved before the launcher is bought.");
            await DockAt(station.SitesOffering(SiteServices.Store)[0]);
            Press($"weapon:{launcher.Id}");
            Require(gunner.Profile!.Upgrades.Contains(launcher.Id) && readWorld().Player.Missile is null && FindAction($"weapon:{launcher.Id}").Text == "NO AMMO",
                $"The {launcher.Name} must wait for its {rockets.Name}, got '{client.Station.StatusText}'.");
            Press($"ammo:{rockets.Id}");
            var loaded = gunner.Profile!.Inventory.GetValueOrDefault(rockets.Id);
            Require(loaded > 1 && readWorld().Player.Missile?.Id == launcher.Id && FindAction($"weapon:{launcher.Id}").Text == "FITTED",
                $"Buying {rockets.Name} must fit the {launcher.Name} to the ship being flown, got {loaded} aboard and '{readWorld().Player.Missile?.Name}'.");
            client.Station.ShowTab(WeaponsTab);
            for (var frame = 0; frame < 3; frame++) await nextPhysicsFrame();
            foreach (var column in new[] { "weapon:", "sellupgrade:" })
            {
                var edges = station.Weapons.Select(w => (w.Name, Left: FindAction(column + w.Id).GlobalPosition.X)).ToArray();
                Require(edges.All(e => Math.Abs(e.Left - edges[0].Left) < 0.5f && e.Left > 0),
                    $"Every '{column}' button must start at the same place, got {string.Join(", ", edges.Select(e => $"{e.Name} {e.Left:0}"))}.");
            }
            await Undock();
            Teleport(open);
            await FireMissile(loaded - 1);
            client.ReopenProfileFromDisk();
            gunner = client.Session!;
            Require(readWorld().Player.Missile?.Id == launcher.Id && readWorld().Cargo.Quantity(rockets.Id) == loaded - 1,
                $"After a relaunch the {launcher.Name} must still be fitted with {loaded - 1} {rockets.Name}, got '{readWorld().Player.Missile?.Name}' and {readWorld().Cargo.Quantity(rockets.Id)}.");
            Teleport(open);
            await FireMissile(loaded - 2);
            GD.Print($"STATION SMOKE PASS: the {launcher.Name} bought at the store was fitted, fired with N, used one of its {rockets.Name} a shot, saved once, and stayed fitted after a relaunch");

            // A disabling blast that catches the pilot's own ship shows on the flight display, and goes when the time is up.
            const string skithist = "2001", bioPulse = "1053";
            client.ReopenProfileFromDisk(Path.Combine(secondRoot, "bomb-pilot"));
            client.ShowShipPicker();
            await nextPhysicsFrame();
            Require(client.Picker.Press(skithist) && client.ActiveHullId == skithist, $"Choosing the Skithist must start the pilot in it: {client.Picker.StatusText}");
            var bomber = client.Session!;
            var projector = station.Weapons.Single(w => w.Id == bioPulse);
            for (var wave = 0; bomber.Profile!.Wallet < projector.Price; wave++)
                Require((await bomber.GrantKillRewardAsync("smoke-bomb", new TargetKill("smoke", WorldSimulation.PlayerShipId, 0, wave)))?.Status == TransactionStatus.Applied,
                    "The smoke credits must be saved before the bomb projector is bought.");
            await DockAt(station.SitesOffering(SiteServices.Store)[0]);
            Press($"weapon:{projector.Id}");
            Require(readWorld().Player.Bomb?.Id == projector.Id, $"The {projector.Name} must be fitted once bought, got '{readWorld().Player.Bomb?.Name}'.");
            await Undock();
            // Ten open tiles in a row that end at a wall on the right, clear for a ship on both sides.
            var walls = readWorld().Map!;
            var (tileX, tileY) = SectorMap.TileOf(open);
            var (wallX, wallY) = Enumerable.Range(1, walls.Height / 2).SelectMany(row => new[] { tileY - row, tileY + row })
                .SelectMany(y => Enumerable.Range(10, walls.Width - 20).Select(x => (X: x, Y: y)))
                .First(t => walls.IsBlockedTile(t.X, t.Y) && Enumerable.Range(1, 9).All(back => Enumerable.Range(-2, 5).All(side =>
                    walls.InBounds(t.X - back, t.Y + side) && !walls.IsBlockedTile(t.X - back, t.Y + side)
                    && !walls.IsSafeAt(new System.Numerics.Vector2(t.X - back + 0.5f, t.Y + side + 0.5f) * SectorMap.TileSize))));
            readWorld().RestorePlayer(new System.Numerics.Vector2(wallX - 5, wallY + 0.5f) * SectorMap.TileSize, 0, readWorld().Player.Definition.Defense.MaximumHull);
            await nextPhysicsFrame();
            Require(hud.SystemsOffWarning == "", $"No system may read as off before the hit, got '{hud.SystemsOffWarning}'.");
            SendKey(Key.B, true);
            for (var frame = 0; frame < 60 && hud.SystemsOffWarning == ""; frame++) await nextPhysicsFrame();
            SendKey(Key.B, false);
            Require(hud.SystemsOffWarning == "THRUST OFF 1 s  /  ENERGY RECHARGE OFF 1 s", $"The {projector.Name}'s own blast must show both systems off, got '{hud.SystemsOffWarning}'.");
            for (var frame = 0; frame < 60 && hud.SystemsOffWarning != ""; frame++) await nextPhysicsFrame();
            Require(hud.SystemsOffWarning == "", $"The warning must go when the systems work again, got '{hud.SystemsOffWarning}'.");
            GD.Print($"STATION SMOKE PASS: the {projector.Name}'s blast off a wall caught its own ship, and the flight display showed the systems off until they worked again");

            // A defensive weapon fits a slot of its own, fires with V and lies behind the ship.
            const string wakeCaster = "3018", bioOrbitor = "3019";
            foreach (var id in new[] { wakeCaster, bioOrbitor })
            {
                var defense = station.Weapons.Single(w => w.Id == id);
                for (var wave = 0; bomber.Profile!.Wallet < defense.Price; wave++)
                    Require((await bomber.GrantKillRewardAsync($"smoke-defense-{id}", new TargetKill("smoke", WorldSimulation.PlayerShipId, 0, wave)))?.Status == TransactionStatus.Applied,
                        "The smoke credits must be saved before the defensive weapon is bought.");
                await DockAt(station.SitesOffering(SiteServices.Store)[0]);
                Press($"weapon:{id}");
                Require(readWorld().Player.Defense?.Id == id && readWorld().Player.Bomb?.Id == projector.Id && FindAction($"weapon:{id}").Text == "FITTED",
                    $"The {defense.Name} must be fitted once bought, beside the {projector.Name}, got '{readWorld().Player.Defense?.Name}'.");
                await Undock();
                Teleport(open);
                await FireDefense(id);
            }
            client.ReopenProfileFromDisk();
            Teleport(open);
            Require(readWorld().Player.Defense?.Id == bioOrbitor, $"After a relaunch the Bio Orbitor must still be fitted, got '{readWorld().Player.Defense?.Name}'.");
            await FireDefense(bioOrbitor);
            GD.Print("STATION SMOKE PASS: the Wake Caster and the Bio Orbitor bought at the store were fitted, fired with V, and the dearer one stayed fitted after a relaunch");

            async Task FireDefense(string id)
            {
                var shots = readWorld().Player.Defense!.Shots!.Select(s => s.Projectile.Id).ToHashSet();
                await nextPhysicsFrame();
                Require(hud.TelemetryText.Contains($"{readWorld().Player.Defense!.Name}  (V)", StringComparison.Ordinal), $"The flight display must name the defensive weapon and its key, got '{hud.TelemetryText}'.");
                var before = readWorld().ShotsFired;
                SendKey(Key.V, true);
                for (var frame = 0; frame < 60 && readWorld().ShotsFired == before; frame++) await nextPhysicsFrame();
                SendKey(Key.V, false);
                var fired = readWorld().Projectiles.Where(p => shots.Contains(p.WeaponId)).ToArray();
                Require(readWorld().ShotsFired == before + 1 && fired.Length >= 2, $"V must fire both shots of weapon {id}, got {readWorld().ShotsFired - before} and {fired.Length} in flight.");
                if (id != wakeCaster) return;
                var ship = readWorld().Player;
                var ahead = new System.Numerics.Vector2(MathF.Cos(ship.Heading), MathF.Sin(ship.Heading));
                Require(fired.All(p => System.Numerics.Vector2.Dot(p.Position - ship.Position, ahead) < -ship.Radius), $"The Wake Caster's pellets must lie behind the ship, got {string.Join(", ", fired.Select(p => p.Position - ship.Position))} at heading {ship.Heading}, speed {ship.Velocity}.");
            }

            async Task FireMissile(int left)
            {
                var before = readWorld().ShotsFired;
                SendKey(Key.N, true);
                for (var frame = 0; frame < 30 && readWorld().ShotsFired == before; frame++) await nextPhysicsFrame();
                SendKey(Key.N, false);
                for (var frame = 0; frame < 180 && (gunner.Profile!.Inventory.GetValueOrDefault(rockets.Id) != left || client.PendingPickups > 0); frame++) await nextPhysicsFrame();
                Require(readWorld().ShotsFired == before + 1 && readWorld().Cargo.Quantity(rockets.Id) == left && gunner.Profile!.Inventory.GetValueOrDefault(rockets.Id) == left,
                    $"N must fire one of the {rockets.Name} and save it once, got {readWorld().ShotsFired - before} shots, {readWorld().Cargo.Quantity(rockets.Id)} aboard and {gunner.Profile!.Inventory.GetValueOrDefault(rockets.Id)} saved.");
            }

            GD.Print("CLIENT_STATION_SMOKE_PASS: HUD, pickup save retry, kill reward and duplicate, no target re-arm on reset with a new world id, original mineral pickup kept across a failed save and reload then saved once, refinery dock and refine, Trading Post instant wreckage trade and timed refined-ore trade, Repair Dock timed original repair and guard, the 60-second dock rule's warning, spectator mode and return at the team spawn in the same or another owned ship, Cold Harbor store and hangar for the first pilot's team, upgrade effect and resale (kept across destruction and relaunch), inactive-upgrade and funds refusals, no pile respawn on reset, reload or relaunch, sector kept across relaunch, ship picker keeping hull damage, Full Repair for 500, destruction penalty with the cargo dropped into space, ship save, reload and reopen, Free Traders join into deep space kept across a relaunch verified.");
            return true;
        }
        catch (Exception exception)
        {
            GD.PushError($"CLIENT_STATION_SMOKE_FAILED: {exception.Message}");
            return false;
        }
        finally
        {
            foreach (var key in new[] { Key.W, Key.F, Key.Escape, Key.Space, Key.N, Key.B, Key.V }) SendKey(key, false);
            client.ClearPickupSaveFailure();
            resetSector();
        }
    }

    /// <summary>Sector saves are coalesced to one per half second and rewards wait for them, so allow up to a second.</summary>
    private async Task RewardsSaved()
    {
        await nextPhysicsFrame();
        for (var frame = 0; frame < 60 && (client.PendingPickups > 0 || client.PendingKillRewards > 0); frame++) await nextPhysicsFrame();
    }

    private static bool Same(PlayerProfile a, PlayerProfile b) =>
        a.Revision == b.Revision && a.Wallet == b.Wallet && a.Inventory.SequenceEqual(b.Inventory) && a.Upgrades.SequenceEqual(b.Upgrades) && a.Ship == b.Ship;

    /// <summary>Flies straight onto a site (a teleport stands in for the flight) and docks there with the native key.</summary>
    private async Task DockAt(RogueTrader.Trading.ServiceSite site)
    {
        Teleport(new System.Numerics.Vector2(site.X, site.Y));
        await nextPhysicsFrame();
        SendKey(Key.F, true);
        SendKey(Key.F, false);
        await nextPhysicsFrame();
        Require(client.StationVisible && client.DockedSite?.StationId == site.StationId && client.Station.Service == site.Service
            && client.Station.TitleText == site.Name.ToUpperInvariant(),
            $"F at {site.Name} must open its {site.Service} page, got '{client.Station.TitleText}'.");
    }

    private async Task Undock()
    {
        SendKey(Key.Escape, true);
        SendKey(Key.Escape, false);
        await nextPhysicsFrame();
        Require(!client.StationVisible, "Escape must undock.");
    }

    private void Teleport(System.Numerics.Vector2 position)
    {
        var player = readWorld().Player;
        readWorld().RestorePlayer(position, player.Heading, player.Hull);
    }

    private void Press(string action) => FindAction(action).EmitSignal(Button.SignalName.Pressed);

    private Button FindAction(string action) =>
        client.Station.FindChildren("*", "Button", true, false).Cast<Button>()
            .Where(button => !button.IsQueuedForDeletion())
            .Single(button => button.HasMeta("station_action") && button.GetMeta("station_action").AsString() == action);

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

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
