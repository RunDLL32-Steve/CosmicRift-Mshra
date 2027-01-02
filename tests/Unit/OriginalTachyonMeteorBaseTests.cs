using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F142-RT-F144 data/reference pins only: ITM/Rogue_mp.itm (v57) rows 67, 72 and 73, resolved through the
/// existing unmodified <see cref="OriginalItemReferenceResolver"/>. Every value is raw, exactly as stored;
/// no field is scaled or interpreted, no behaviour is asserted, and no BLO archive or member is read.
/// Sell -1 is kept raw and flagged <c>IsNegativeSentinel</c>; held-category mapping, BLO members and
/// reverse references stay in <c>Unresolved</c> or empty rather than guessed. Field names from the
/// InfantryOnline emulator parser are upstream-parser names, not original-executable evidence.
/// Tests are skipped without the original assets.
/// </summary>
public sealed class OriginalTachyonMeteorBaseTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static readonly ItemPin[] Pins =
    [
        new()
        {
            Row = 67, Id = 1006, Name = "Tachyon Rocket Launcher", Category = "Rocket/Missile Systems",
            RecordType = 6, FieldCount = 227, Mass = 0, Buy = 7000, Sell = 3000, Logic = "10|3|15|16",
            Skills = [(10, "Zag'Gir"), (3, "Kragath"), (15, "Excelsior"), (16, "Ravager")],
            AmmoItem = 2007, ExplodeItem = 0,
            Assets =
            [
                (23, "None", "None"), (71, "None", "None"), (79, "None", "None"), (175, "None", "None"),
                (183, "terranweapons", "TerranMissileA"), (191, "None", "None"),
                (199, "ExplosionEffects", "thrust2"), (207, "ExplosionEffects", "bombHit1_"),
                (215, "WeaponSounds", "missile2"), (219, "WeaponSounds", "Explode1"), (223, "None", "None"),
            ],
            Fields = new()
            {
                [6] = "Launch System firing a heavy rocket loaded with a Tachyon Warhead.",
                [13] = "-1", [20] = "9", [31] = "2007", [94] = "-550", [101] = "3500", [110] = "-2000",
                [142] = "0", [147] = "",
            },
        },
        new()
        {
            Row = 72, Id = 1007, Name = "Meteor", Category = "Child Effects",
            RecordType = 6, FieldCount = 227, Mass = 1000, Buy = 0, Sell = -1, Logic = "!%1",
            Percents = [1], AmmoItem = 0, ExplodeItem = 0,
            Assets =
            [
                (23, "None", "None"), (71, "None", "None"), (79, "None", "None"), (175, "None", "None"),
                (183, "creffects", "Meteor"), (191, "None", "None"),
                (199, "creffects", "MeteorTrail"), (207, "ExplosionEffects", "bombhit3_"),
                (215, "None", "None"), (219, "WeaponSounds", "Explode1"), (223, "None", "None"),
            ],
            Fields = new()
            {
                [6] = "", [13] = "-1", [20] = "6", [31] = "0", [94] = "0", [101] = "4250", [110] = "2000",
                [142] = "0", [147] = "",
            },
        },
        new()
        {
            Row = 73, Id = 3002, Name = "BaseStationCannon", Category = "SpecialEffects",
            RecordType = 8, FieldCount = 109, Mass = 0, Buy = 0, Sell = -1, Logic = "",
            Entries = [(97, 1038, "PirateStationCannon"), (103, 1038, "PirateStationCannon")],
            Assets =
            [
                (23, "None", "None"), (71, "None", "None"), (79, "None", "None"), (93, "None", "None"),
            ],
            Fields = new()
            {
                [6] = "", [13] = "0", [20] = "0", [93] = "None", [94] = "None", [95] = "0", [96] = "0",
                [97] = "1038", [98] = "10", [99] = "15", [100] = "0", [101] = "0", [102] = "0",
                [103] = "1038", [104] = "-10", [105] = "15", [106] = "0", [107] = "0", [108] = "0",
            },
        },
    ];

    [RequiresOriginalAssetsFact]
    public void RowsMatchTheirPins() => OriginalItemPins.AssertRows(Pins);

    [RequiresOriginalAssetsFact]
    public void LookupsRepeatAndFailWithoutATrace() => OriginalItemPins.AssertStable(Pins);

    [Fact]
    public void MissingAssetsSkipInsteadOfPassing() => OriginalItemPins.AssertGated(GetType());

    [RequiresOriginalAssetsFact]
    public void CommonSourceExchangeAndUnresolvedKinds()
    {
        (int Id, int BloMembers, int TotalUnresolved)[] expected = [(1006, 5, 6), (1007, 4, 5), (3002, 0, 1)];
        foreach (var (id, bloMembers, totalUnresolved) in expected)
        {
            var p = Resolve(id);
            Assert.Equal("ITM/Rogue_mp.itm", p.SourceFile);
            Assert.Equal("v57", p.VersionToken);
            Assert.Null(p.ExchangeLogicCopy);
            Assert.Null(p.ExchangeTargetSkill);
            Assert.Null(p.ExchangeTargetHull);
            Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
            Assert.Equal(1, p.Unresolved.Count(u => u.Kind == "HeldCategoryMapping" && u.FieldIndex == 20));
            Assert.Equal(bloMembers, p.Unresolved.Count(u => u.Kind == "BloMember"));
            Assert.Equal(totalUnresolved, p.Unresolved.Count);
            Assert.Equal(p.FieldCount, p.NamedFields.Count + p.UnnamedFieldIndices.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void DescriptionsAndSellSentinels()
    {
        Assert.Equal("Launch System firing a heavy rocket loaded with a Tachyon Warhead.", Resolve(1006).Description);
        Assert.Equal("", Resolve(1007).Description);
        Assert.Equal("", Resolve(3002).Description);

        Assert.Equal((3000, false), (Resolve(1006).Sell.Value, Resolve(1006).Sell.IsNegativeSentinel));
        Assert.Equal((-1, true), (Resolve(1007).Sell.Value, Resolve(1007).Sell.IsNegativeSentinel));
        Assert.Equal((-1, true), (Resolve(3002).Sell.Value, Resolve(3002).Sell.IsNegativeSentinel));
        Assert.Equal("-1", Resolve(1007).Fields[15].Value);
        Assert.Equal("-1", Resolve(3002).Fields[15].Value);
    }

    [RequiresOriginalAssetsFact]
    public void SkillLogicOrderAndPercents()
    {
        var launcher = Resolve(1006);
        Assert.Equal("10|3|15|16", launcher.LogicRaw);
        Assert.Equal([10, 3, 15, 16], launcher.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Zag'Gir", "Kragath", "Excelsior", "Ravager"], launcher.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(launcher.PercentReferences);

        var meteor = Resolve(1007);
        Assert.Equal("!%1", meteor.LogicRaw);
        Assert.Empty(meteor.SkillReferences);
        Assert.Equal([1], meteor.PercentReferences);

        var cannon = Resolve(3002);
        Assert.Equal("", cannon.LogicRaw);
        Assert.IsType<SkillLogicEmpty>(cannon.Logic);
        Assert.Empty(cannon.SkillReferences);
        Assert.Empty(cannon.PercentReferences);
    }

    [RequiresOriginalAssetsFact]
    public void Type6EventStringRawFieldsAndChain()
    {
        (int Id, int Ammo, int F94, int F101, int F110, int? ChainAmmoId)[] expected =
        [
            (1006, 2007, -550, 3500, -2000, 2007),
            (1007, 0, 0, 4250, 2000, null),
        ];
        foreach (var (id, ammo, f94, f101, f110, chainAmmoId) in expected)
        {
            var p = Resolve(id);
            Assert.NotNull(p.EventString);
            Assert.True(p.EventString!.IsEmpty);
            Assert.Equal("", p.Fields[147].Value);
            Assert.Equal(ammo, p.AmmoItemRaw!.Value.Value);
            Assert.Equal(0, p.ExplodeItemRaw!.Value.Value);
            Assert.Equal(f94, p.Item.Record.Int(94).Value);
            Assert.Equal(f101, p.Item.Record.Int(101).Value);
            Assert.Equal(f110, p.Item.Record.Int(110).Value);
            Assert.Equal(0, p.Item.Record.Int(142).Value);
            var chain = Assert.IsType<OriginalWeaponChain>(p.Chain);
            Assert.Equal(id, chain.Launcher.Id);
            if (chainAmmoId is null) Assert.Null(chain.Ammo);
            else Assert.Equal(chainAmmoId.Value, chain.Ammo!.Id);
            Assert.False(chain.AmmoIsSelf);
            Assert.Empty(chain.Children);
            Assert.Empty(chain.ChildEntries);
            Assert.Empty(p.MultiItemEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void BaseStationCannonType8EntriesOnly()
    {
        var p = Resolve(3002);
        Assert.Equal(109, p.FieldCount);
        Assert.Equal(109, p.Fields.Count);
        Assert.Null(p.AmmoItemRaw);
        Assert.Null(p.ExplodeItemRaw);
        Assert.Null(p.EventString);
        Assert.Null(p.Chain);

        Assert.Equal(2, p.MultiItemEntries.Count);
        var first = p.MultiItemEntries[0];
        Assert.Equal(1038, first.ItemId);
        Assert.Equal([1038, 10, 15, 0, 0, 0], first.RawFields);
        Assert.Equal(10, first.DeltaX);
        Assert.Equal(15, first.DeltaY);
        Assert.Equal("PirateStationCannon", first.Item!.Name);
        var second = p.MultiItemEntries[1];
        Assert.Equal(1038, second.ItemId);
        Assert.Equal([1038, -10, 15, 0, 0, 0], second.RawFields);
        Assert.Equal(-10, second.DeltaX);
        Assert.Equal(15, second.DeltaY);
        Assert.Equal("PirateStationCannon", second.Item!.Name);
    }

    [RequiresOriginalAssetsFact]
    public void AssetPairTrailingIntsMatchRawRows()
    {
        AssertAssetPairs(1006,
            (23, "None", "None", new[] { 0, 0, 85, 0, 0, 300 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "terranweapons", "TerranMissileA", new[] { 0, 0, 25, 0, 0, 33 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "ExplosionEffects", "thrust2", new[] { 0, 0, 25, -5, -5, 75 }),
            (207, "ExplosionEffects", "bombHit1_", new[] { 0, 0, 25, 0, 0, 80 }),
            (215, "WeaponSounds", "missile2", new[] { 4, 0 }),
            (219, "WeaponSounds", "Explode1", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        AssertAssetPairs(1007,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "creffects", "Meteor", new[] { 0, 0, 0, 0, 0, 85 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "creffects", "MeteorTrail", new[] { 0, 0, 0, -5, -5, 50 }),
            (207, "ExplosionEffects", "bombhit3_", new[] { 0, 0, 0, -5, -5, 80 }),
            (215, "None", "None", new[] { 4, 0 }),
            (219, "WeaponSounds", "Explode1", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        AssertAssetPairs(3002,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (93, "None", "None", new[] { 0, 0, 1038, 10, 15, 0 }));
    }

    private static void AssertAssetPairs(int id, params (int Index, string Archive, string Member, int[] Trailing)[] expected)
    {
        var p = Resolve(id);
        Assert.Equal(expected.Length, p.AssetPairs.Count);
        foreach (var (pair, e) in p.AssetPairs.Zip(expected))
        {
            Assert.Equal(e.Index, pair.FirstFieldIndex);
            Assert.Equal(e.Archive, pair.Archive);
            Assert.Equal(e.Member, pair.Member);
            Assert.Equal(e.Trailing, pair.TrailingInts.Select(t => t.Value));
            Assert.Equal(e.Index + 1 + e.Trailing.Length, pair.LastFieldIndex);
            Assert.Equal(e.Archive == "None" && e.Member == "None", pair.IsNone);
        }
        foreach (var pair in p.AssetPairs.Where(a => !a.IsNone))
            Assert.Contains(p.Unresolved, u => u.Kind == "BloMember" && u.FieldIndex == pair.FirstFieldIndex + 1
                && u.Raw == $"{pair.Archive},{pair.Member}");
        Assert.Equal(p.AssetPairs.Count(a => !a.IsNone), p.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferencesEmptyAndAmmoOfLivesOn2007()
    {
        foreach (var id in new[] { 1006, 1007, 3002 })
        {
            Assert.Empty(Resolve(id).ReverseReferences);
            Assert.Empty(Resolve(id).VehicleReferences);
        }
        var ammo = Resolve(2007);
        Assert.Single(ammo.ReverseReferences);
        var r = Assert.Single(ammo.ReverseReferences);
        Assert.Equal(OriginalItemReverseKinds.AmmoOf, r.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(67, r.Row);
        Assert.Equal(31, r.FieldIndex);
        Assert.Equal(1006, r.RecordId);
        Assert.Equal("Tachyon Rocket Launcher", r.RecordName);
        Assert.Equal("f[31]=2007", r.Detail);
    }

    [RequiresOriginalAssetsFact]
    public void MixedWrongValuesAreFound()
    {
        var resolver = Resolver.Value;
        ItemPin[] wrong =
        [
            Pins[0] with { Sell = 3001 },
            Pins[0] with { Skills = [.. Pins[0].Skills.Reverse()] },
            Pins[0] with { Fields = new() { [94] = "-551" } },
            Pins[1] with { Percents = [] },
            Pins[2] with { Entries = [(98, 1038, "PirateStationCannon"), Pins[2].Entries[1]] },
            Pins[2] with { Entries = [(97, 1038, "Tachyon Rocket Launcher"), Pins[2].Entries[1]] },
        ];
        foreach (var pin in wrong)
            Assert.NotEmpty(OriginalItemPins.Differences(pin, resolver.Resolve(pin.Id)));
        Assert.Empty(OriginalItemPins.Differences(Pins[0], resolver.Resolve(Pins[0].Id)));
    }

    [RequiresOriginalAssetsFact]
    public void DuplicatePinIdsOrRowsAreRejected()
    {
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => OriginalItemPins.AssertRows([Pins[0], Pins[0]]));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => OriginalItemPins.AssertRows([Pins[0], Pins[1] with { Row = Pins[0].Row }]));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => OriginalItemPins.AssertRows([Pins[0], Pins[1] with { Id = Pins[0].Id }]));
    }

    [RequiresOriginalAssetsFact]
    public void InvalidIdsThrowWithoutChangingEarlierLookups()
    {
        var first = Resolve(1006);
        foreach (var bad in new[] { 999999, 0, -1 })
            Assert.Throws<KeyNotFoundException>(() => Resolve(bad));
        Assert.Empty(OriginalItemPins.Differences(Pins[0], first));
        Assert.Equal("Tachyon Rocket Launcher", first.Name);
    }
}
