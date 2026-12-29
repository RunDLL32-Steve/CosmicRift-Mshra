using System.Collections.Immutable;
using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F053 Free Traders: CFG [TeamInfo4] (MaxPlayers 10, no station, no SpecificTeam warp), chosen by hand through the emulator's
/// <c>?team</c> rules (<see cref="TeamSwitch"/>), entered through the DeepSpaceWarpA escape, and kept on the profile across a relogin.
/// </summary>
public sealed class FreeTradersTests
{
    private const string Pilot = "free-trader-pilot";
    private const int Free = OriginalMapBuilder.FreeTradersTeam;

    private static IReadOnlyList<TeamDefinition> Teams() => TestWorld.RogueCatalog().Sector.Teams;

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    /// <summary>A profile that already holds the given cargo (NEW test fixture quantities).</summary>
    private static async Task<(StationProfileSession Session, IProfileRepository Repo)> OpenWithHoldAsync(IReadOnlyDictionary<string, int> hold, IProfileRepository? repo = null)
    {
        repo ??= new InMemoryProfileRepository();
        if ((await repo.LoadAsync(Pilot)).Profile is null)
        {
            var seed = PlayerProfile.CreateNew(Pilot, 0, "starter_interceptor") with { Inventory = ImmutableSortedDictionary.CreateRange(StringComparer.Ordinal, hold) };
            Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(seed)).Status);
        }
        var session = new StationProfileSession(repo, LoadStation(), "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(Pilot)).Succeeded);
        return (session, repo);
    }

    // ---- Team data ----------------------------------------------------------------------------------------------------

    [Fact]
    public void TheTeamList_IncludesFreeTraders_WithNoHomeStationAndNoAutoBalance()
    {
        var team = Assert.Single(Teams(), t => t.Index == Free);
        Assert.Equal(("Free Traders", 10, false, false), (team.Name, team.MaxPlayers, team.HasHomeStation, team.AutoBalanced));
        Assert.All(Teams().Where(t => t.Index != Free), t => Assert.True(t.HasHomeStation && t.AutoBalanced));
        // No station sells from a Free Traders store: the stores are exactly the four militia home stores.
        Assert.Equal(4, LoadStation().SitesOffering(SiteServices.Store).Count());
    }

    [RequiresOriginalAssetsFact]
    public void TheTeamDataAndRulesMatchTheCfg()
    {
        var cfg = OriginalCfg.LoadRogue(OriginalAssets.Root!);
        var info = OriginalTeamInfo.Read(cfg, Free);
        Assert.Equal(("Free Traders", 10, 85), (info.Name, info.MaxPlayers, info.HAdjust));
        var arena = cfg.Section("Arena");
        Assert.Equal((5, 1, 5000), (arena.Int("MaxPerFrequency"), arena.Int("AllowPrivateFrequencies"), arena.Int("FrequencyMax")));
        Assert.True(arena.Int("AllowManualTeamSwitch") != 0 == TeamSwitch.ManualSwitchAllowed); // the emulator reads the key as a bool
        Assert.Equal(TeamSwitch.MinimumEnergy, arena.Int("TeamSwitchMinEnergy") / 1000);
        Assert.Equal(TeamSwitch.MaxPerPrivateFrequency, arena.Int("MaxPerFrequency"));
        var ev = cfg.Section("Event");
        Assert.Equal("eventHold1,eventJoinTeam", ev.Find("ManualJoinTeam")!.Value);
        Assert.Equal("eventHold1,eventHold2,setenergy=10000,warp=0", ev.Find("JoinTeam")!.Value);
        // The wipe lists name exactly the items whose ids TeamSwitch.JoinHoldItemIds holds.
        var names = (ev.Find("Hold1")!.Value + "," + ev.Find("Hold2")!.Value).Split(',')
            .Select(a => a.Split('=')[1]).Where(n => !n.Equals("null wreckage", StringComparison.OrdinalIgnoreCase)).ToArray();
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var ids = names.Select(n => items.Items.Single(i => i.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Id.ToString()).OrderBy(x => x).ToArray();
        Assert.Equal(ids, TeamSwitch.JoinHoldItemIds.OrderBy(x => x).ToArray());
        // TeamChangeEnabled per terrain: shipped map rules equal the CFG.
        for (var t = 0; t < SectorMap.TerrainCount; t++)
            Assert.Equal(cfg.Section($"Terrain{t}").Int("TeamChangeEnabled") == 1, TestWorld.RogueMap.TerrainRules[t].TeamChangeEnabled);
    }

    [Fact]
    public void TeamChange_IsAllowedInStoreZonesButNotOnOpenSpaceRepairDocksOrRefineries()
    {
        var rules = TestWorld.RogueMap.TerrainRules;
        Assert.False(rules[0].TeamChangeEnabled);
        Assert.False(rules[9].TeamChangeEnabled);
        Assert.False(rules[15].TeamChangeEnabled);
        Assert.True(rules[10].TeamChangeEnabled);
        var spawn = Teams()[0].Spawn;
        Assert.True(TestWorld.RogueMap.RuleAt(new Vector2(spawn.X, spawn.Y)).TeamChangeEnabled); // Cold Harbor's store zone
    }

    // ---- Balance ------------------------------------------------------------------------------------------------------

    [Fact]
    public void AutoBalance_NeverPicksFreeTraders_EvenWhenItIsTheEmptiestTeam()
    {
        var roster = new TeamRoster(Teams());
        var joined = Enumerable.Range(0, 40).Select(i => roster.Join($"p{i}")!.Index).ToArray();
        Assert.DoesNotContain(Free, joined);
        Assert.Equal(0, roster.CountOf(Free));
        Assert.Null(roster.Join("p40")); // the four militia teams are full at 10 each; Free Traders stays empty
        Assert.Equal(Free, roster.MoveTo("p40x", Free)!.Index);
        Assert.Equal(0, new TeamRoster(Teams()).Join("first")!.Index); // Steve's rule: the first pilot is Cold Harbor
    }

    // ---- Switch rules -------------------------------------------------------------------------------------------------

    [Fact]
    public void ASwitchFollowsTheEmulatorRules()
    {
        var roster = new TeamRoster(Teams());
        roster.Join(Pilot);
        var ok = TeamSwitch.Evaluate(roster, Pilot, Free, 1000, true);
        Assert.True(ok.Allowed && ok.Changes);
        Assert.Equal(TeamSwitchRefusal.WrongTerrain, TeamSwitch.Evaluate(roster, Pilot, Free, 1000, false).Refusal);
        Assert.Equal(TeamSwitchRefusal.NotEnoughEnergy, TeamSwitch.Evaluate(roster, Pilot, Free, TeamSwitch.MinimumEnergy - 1, true).Refusal);
        Assert.True(TeamSwitch.Evaluate(roster, Pilot, Free, TeamSwitch.MinimumEnergy, true).Allowed);
        Assert.Equal(TeamSwitchRefusal.NotChoosable, TeamSwitch.Evaluate(roster, Pilot, 1, 1000, true).Refusal); // a militia team is not picked by hand
        Assert.Equal(TeamSwitchRefusal.NotChoosable, TeamSwitch.Evaluate(roster, Pilot, 99, 1000, true).Refusal);
        Assert.Equal(TeamSwitchRefusal.NotInSector, TeamSwitch.Evaluate(roster, "stranger", Free, 1000, true).Refusal);
        // Already on a militia team: asking for the balance rule changes nothing.
        var stay = TeamSwitch.Evaluate(roster, Pilot, null, 1000, true);
        Assert.True(stay.Allowed && !stay.Changes);
    }

    [Fact]
    public void FreeTraders_TakesAtMostTenPilots()
    {
        var roster = new TeamRoster(Teams());
        roster.Join(Pilot);
        for (var i = 0; i < 10; i++) Assert.NotNull(roster.MoveTo($"trader{i}", Free));
        var full = TeamSwitch.Evaluate(roster, Pilot, Free, 1000, true);
        Assert.Equal(TeamSwitchRefusal.TeamFull, full.Refusal);
        Assert.Null(roster.MoveTo(Pilot, Free));
        // One leaves; the place opens.
        roster.Leave("trader3");
        Assert.True(TeamSwitch.Evaluate(roster, Pilot, Free, 1000, true).Allowed);
    }

    [Fact]
    public void LeavingFreeTraders_ReturnsThePilotToTheEmptiestStationTeam_AndFreesThePlace()
    {
        var roster = new TeamRoster(Teams());
        foreach (var p in new[] { "a", "b", "c" }) roster.Join(p); // 0, 1, 2
        roster.Join(Pilot);                                         // 3
        roster.MoveTo("a", Free);                                   // team 0 now empty
        Assert.Equal(1, roster.CountOf(Free));
        var back = TeamSwitch.Evaluate(roster, "a", null, 1000, true);
        Assert.True(back.Changes);
        Assert.Equal(0, back.Target!.Index); // the emptiest station team
        Assert.Equal(0, roster.Rebalance("a")!.Index);
        Assert.Equal(0, roster.CountOf(Free));
    }

    // ---- Entering deep space ------------------------------------------------------------------------------------------

    [Fact]
    public void AFreeTraderEnters_InsideTheDeepSpaceWarpBox_ThroughTheUnassignedEscape()
    {
        var map = TestWorld.RogueMap;
        var sector = TestWorld.RogueCatalog().Sector;
        var deep = map.WarpFields.Single(w => w.Name == "DeepSpaceWarpA");
        Assert.Equal((WarpFieldMode.Unassigned, 0, 10000, 10000), (deep.Mode, deep.WarpGroup, deep.Width, deep.Height));
        for (ulong seed = 1; seed <= 25; seed++)
        {
            var result = new WarpResolver(map, new SeededWarpRandom(seed)).Resolve(map.InitialEntryWarpGroup, new WarpContext { Team = Free });
            Assert.NotNull(result);
            Assert.True(result!.UsedUnassignedEscape);
            Assert.Equal("DeepSpaceWarpA", result.Field.Name);
            var spawn = TeamEntry.Enter(sector, map, Free, 1, new SeededWarpRandom(seed));
            var at = new Vector2(spawn.X, spawn.Y);
            Assert.InRange(at.X, deep.X - deep.Width / 2f, deep.X + deep.Width / 2f);
            Assert.InRange(at.Y, deep.Y - deep.Height / 2f, deep.Y + deep.Height / 2f);
            Assert.False(map.IsBlocked(at));
            Assert.Equal(0, map.TerrainAt(at)); // open deep space, not a safe zone
            var respawn = TeamEntry.Respawn(sector, map, Free, 1, new SeededWarpRandom(seed));
            Assert.Equal(spawn, respawn); // the same group on entry and after a destruction
        }
        // A militia pilot is not sent there: its own SpecificTeam row is valid, so the escape stays unused.
        Assert.False(new WarpResolver(map, new SeededWarpRandom(1)).Resolve(0, new WarpContext { Team = 0 })!.UsedUnassignedEscape);
    }

    // ---- Persistence, hold wipe, relogin ------------------------------------------------------------------------------

    [Fact]
    public async Task JoiningWipesOreWreckageAndDeployables_KeepsRefinedGoods_AndSavesTheTeam()
    {
        var (session, _) = await OpenWithHoldAsync(new Dictionary<string, int>
        {
            ["2003"] = 7, ["2019"] = 3, ["2005"] = 2, ["2008"] = 1, // Tellerium, Iron Ore, Krandazite, Wreckage
            ["46"] = 1,                                              // Micro Refinery (a Hold2 deployable)
            ["2004"] = 5, ["2020"] = 4,                              // Refined Tellerium and Alloy are not listed in Hold1/Hold2
        });
        var roster = new TeamRoster(Teams());
        roster.Join(Pilot);
        var outcome = await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, 1000, true);
        Assert.True(outcome.Succeeded && outcome.Changed);
        Assert.Equal(Free, outcome.Team!.Index);
        Assert.Equal(new Dictionary<string, int> { ["2003"] = 7, ["2019"] = 3, ["2005"] = 2, ["2008"] = 1, ["46"] = 1 }, outcome.Wiped);
        var profile = session.Profile!;
        Assert.Equal(new Dictionary<string, int> { ["2004"] = 5, ["2020"] = 4 }, profile.Inventory);
        Assert.Equal(Free, profile.ChosenTeam);
        Assert.Equal(Free, roster.TeamOf(Pilot)!.Index);
        // Pressing it again joins nothing and wipes nothing more (and cargo picked up since is kept).
        var revision = profile.Revision;
        var again = await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, 1000, true);
        Assert.True(again.Succeeded && !again.Changed);
        Assert.Equal(revision, session.Profile!.Revision);
    }

    [Fact]
    public async Task ARefusedSwitch_ChangesNeitherTheTeamNorTheHold()
    {
        var (session, _) = await OpenWithHoldAsync(new Dictionary<string, int> { ["2003"] = 7 });
        var roster = new TeamRoster(Teams());
        roster.Join(Pilot);
        var revision = session.Profile!.Revision;
        foreach (var (energy, terrain) in new[] { (100f, true), (1000f, false) })
        {
            var outcome = await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, energy, terrain);
            Assert.False(outcome.Succeeded);
        }
        Assert.Equal(7, session.Profile!.Inventory["2003"]);
        Assert.Null(session.Profile.ChosenTeam);
        Assert.Equal(revision, session.Profile.Revision);
        Assert.Equal(0, roster.TeamOf(Pilot)!.Index);
    }

    [Fact]
    public async Task ARelogin_KeepsTheChosenTeam_WithoutWipingOrMovingAnything()
    {
        var (session, repo) = await OpenWithHoldAsync(new Dictionary<string, int> { ["2003"] = 7 });
        var roster = new TeamRoster(Teams());
        roster.Join(Pilot);
        Assert.True((await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, 1000, true)).Succeeded);
        // Cargo mined afterwards is the pilot's own and survives a relogin.
        var mined = await session.GrantPickupAsync("world", new CargoPickup(1, "pile", "2003", 4, 10));
        Assert.Equal(TransactionStatus.Applied, mined.Status);
        // A new process: new roster and new session over the same saved profile.
        var (relogin, _) = await OpenWithHoldAsync(new Dictionary<string, int>(), repo);
        var freshRoster = new TeamRoster(Teams());
        var team = TeamSwitch.Restore(freshRoster, Pilot, relogin.Profile!.ChosenTeam);
        Assert.Equal(Free, team!.Index);
        Assert.Equal(Free, freshRoster.TeamOf(Pilot)!.Index);
        Assert.Equal(4, relogin.Profile.Inventory["2003"]);
        // Going back to the militia is saved too, and the next login follows the balance rule again.
        Assert.True((await TeamSwitch.SwitchAsync(freshRoster, relogin, Pilot, null, 1000, true)).Succeeded);
        Assert.Null(relogin.Profile.ChosenTeam);
        var (third, _) = await OpenWithHoldAsync(new Dictionary<string, int>(), repo);
        Assert.Equal(0, TeamSwitch.Restore(new TeamRoster(Teams()), Pilot, third.Profile!.ChosenTeam)!.Index);
    }

    private static ShipCondition DeepSpaceDestination(float hull)
    {
        var entry = TeamEntry.Enter(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, Free, 1, new SeededWarpRandom(7));
        return new ShipCondition(hull, entry.X, entry.Y, entry.Heading);
    }

    [Fact]
    public async Task ASwitchForAnotherPilotThanTheOpenProfile_IsRefused_AndChangesNothing()
    {
        const string Other = "other-pilot";
        var repo = new InMemoryProfileRepository();
        foreach (var (id, ore) in new[] { (Pilot, 7), (Other, 5) })
        {
            var seed = PlayerProfile.CreateNew(id, 0, "starter_interceptor") with { Inventory = ImmutableSortedDictionary.CreateRange(StringComparer.Ordinal, new Dictionary<string, int> { ["2003"] = ore }) };
            Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(seed)).Status);
        }
        var a = new StationProfileSession(repo, LoadStation(), "starter_interceptor", TestCargo.Capacity);
        var b = new StationProfileSession(repo, LoadStation(), "starter_interceptor", TestCargo.Capacity);
        Assert.True((await a.OpenOrCreateAsync(Pilot)).Succeeded && (await b.OpenOrCreateAsync(Other)).Succeeded);
        var roster = new TeamRoster(Teams());
        roster.Join(Pilot);
        roster.Join(Other);
        var (aRev, bRev, aTeam, bTeam) = (a.Profile!.Revision, b.Profile!.Revision, roster.TeamOf(Pilot)!.Index, roster.TeamOf(Other)!.Index);

        // A's session with B's pilot id, and B's session with A's: both refused before anything is evaluated or saved.
        foreach (var (session, pilot) in new[] { (a, Other), (b, Pilot) })
        {
            var outcome = await TeamSwitch.SwitchAsync(roster, session, pilot, Free, 1000, true, DeepSpaceDestination(50));
            Assert.Equal(TeamSwitchRefusal.IdentityMismatch, outcome.Refusal);
            Assert.False(outcome.Succeeded || outcome.Changed);
        }
        Assert.Equal((aRev, 7, (int?)null, aTeam), (a.Profile!.Revision, a.Profile.Inventory["2003"], a.Profile.ChosenTeam, roster.TeamOf(Pilot)!.Index));
        Assert.Equal((bRev, 5, (int?)null, bTeam), (b.Profile!.Revision, b.Profile.Inventory["2003"], b.Profile.ChosenTeam, roster.TeamOf(Other)!.Index));
        Assert.Equal(a.Profile.Wallet, (await repo.LoadAsync(Pilot)).Profile!.Wallet);
        Assert.Null((await repo.LoadAsync(Pilot)).Profile!.ChosenTeam);

        // The matching request, and a retry of it, still work; B stays untouched.
        Assert.True((await TeamSwitch.SwitchAsync(roster, a, Pilot, Free, 1000, true)).Changed);
        Assert.True((await TeamSwitch.SwitchAsync(roster, a, Pilot, Free, 1000, true)).Succeeded);
        Assert.Equal((Free, false), (a.Profile!.ChosenTeam, a.Profile.Inventory.ContainsKey("2003")));
        Assert.Equal((bRev, 5, (int?)null, bTeam), (b.Profile!.Revision, b.Profile.Inventory["2003"], b.Profile.ChosenTeam, roster.TeamOf(Other)!.Index));
    }

    [Fact]
    public async Task AFailedCombinedSave_ChangesNeitherTeamNorHoldNorPosition_AndARetryWipesOnce()
    {
        var inner = new InMemoryProfileRepository();
        var repo = new RogueTrader.UnitTests.Persistence.FaultInjectingProfileRepository(inner);
        var (session, _) = await OpenWithHoldAsync(new Dictionary<string, int> { ["2003"] = 7, ["2004"] = 5 }, repo);
        Assert.True((await session.SaveShipAsync(61f, 3000, 4000, 1.5f)).Saved);
        var before = session.Profile!;
        var destination = DeepSpaceDestination(61f);
        var roster = new TeamRoster(Teams());
        roster.Join(Pilot);

        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.FailBeforeWrite;
        var failed = await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, 1000, true, destination);
        Assert.Equal(TeamSwitchRefusal.NotSaved, failed.Refusal);
        Assert.Equal(0, roster.TeamOf(Pilot)!.Index);
        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.None;
        var disk = (await inner.LoadAsync(Pilot)).Profile!;
        Assert.Equal((before.Revision, 7, (int?)null), (disk.Revision, disk.Inventory["2003"], disk.ChosenTeam));
        Assert.Equal(before.Ship, disk.Ship); // still the old station position

        // The player retries (the client reloads after a failed save): one wipe, team and destination together.
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.True((await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, 1000, true, destination)).Changed);
        // Cargo collected afterwards survives a repeated press.
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("world", new CargoPickup(1, "pile", "2003", 4, 10))).Status);
        Assert.True((await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, 1000, true, destination)).Succeeded);
        Assert.Equal(4, session.Profile!.Inventory["2003"]);

        // Reopen: Free Traders, inside the DeepSpaceWarpA box, original hull, the wipe applied exactly once.
        var (reopened, _) = await OpenWithHoldAsync(new Dictionary<string, int>(), inner);
        var profile = reopened.Profile!;
        Assert.Equal(Free, profile.ChosenTeam);
        Assert.Equal((4, 5), (profile.Inventory["2003"], profile.Inventory["2004"]));
        Assert.Equal(61f, profile.Ship!.Hull);
        Assert.InRange(profile.Ship.X, 11700, 21800);
        Assert.InRange(profile.Ship.Y, 10800, 20900);
        Assert.Equal((destination.X, destination.Y), (profile.Ship.X, profile.Ship.Y));
    }

    [Fact]
    public async Task ASaveThatLandedBeforeTheWriteThrew_IsNotWipedAgainOnRetry()
    {
        var inner = new InMemoryProfileRepository();
        var repo = new RogueTrader.UnitTests.Persistence.FaultInjectingProfileRepository(inner);
        var (session, _) = await OpenWithHoldAsync(new Dictionary<string, int> { ["2003"] = 7 }, repo);
        var roster = new TeamRoster(Teams());
        roster.Join(Pilot);
        var destination = DeepSpaceDestination(80f);
        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.ThrowAfterWrite;
        Assert.Equal(TeamSwitchRefusal.NotSaved, (await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, 1000, true, destination)).Refusal);
        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.None;
        // The disk holds the whole switch (never half of it); the player then mines and retries.
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.Equal((Free, false, destination.X), (session.Profile!.ChosenTeam, session.Profile.Inventory.ContainsKey("2003"), session.Profile.Ship!.X));
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("world", new CargoPickup(1, "pile", "2003", 3, 10))).Status);
        Assert.True((await TeamSwitch.SwitchAsync(roster, session, Pilot, Free, 1000, true, destination)).Succeeded);
        Assert.Equal(3, session.Profile!.Inventory["2003"]);
    }

    [Fact]
    public void AProfileWithAChosenTeam_RoundTripsThroughTheSavedFormat_AndOlderFilesReadAsBalanced()
    {
        var profile = PlayerProfile.CreateNew(Pilot, 0, "starter_interceptor") with { ChosenTeam = Free };
        var decoded = ProfileSerializer.Decode(ProfileSerializer.Serialize(profile), []);
        Assert.Equal(Free, decoded.Profile!.ChosenTeam);
        Assert.Equal(10, PlayerProfile.CurrentSchemaVersion);
        // A schema 8 payload (the 60-second dock rule, no chosenTeam) or an older one migrates by advancing the version and reads as the balanced rule.
        var older = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Encoding.UTF8.GetString(ProfileSerializer.Serialize(profile with { ChosenTeam = null })))!.AsObject();
        var payload = System.Text.Json.Nodes.JsonNode.Parse(older["payload"]!.GetValue<string>())!.AsObject();
        payload.Remove("chosenTeam");
        var text = payload.ToJsonString();
        older["payload"] = text;
        older["sha256"] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
        foreach (var version in new[] { 7, 8 })
        {
            older["schemaVersion"] = version;
            var migrated = ProfileSerializer.Decode(System.Text.Encoding.UTF8.GetBytes(older.ToJsonString()), ProfileSchemaMigrations.BuiltIn);
            Assert.Equal(10, migrated.Profile!.SchemaVersion);
            Assert.Null(migrated.Profile.ChosenTeam);
        }
    }
}
