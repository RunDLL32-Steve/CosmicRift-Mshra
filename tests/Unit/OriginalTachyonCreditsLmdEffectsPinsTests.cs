using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F154-RT-F159 (ITM/Rogue_mp.itm rows 83-86, 88-89) through the unmodified
/// <see cref="OriginalItemReferenceResolver"/>. Raw values only; no behaviour, no BLO reading.
/// </summary>
public sealed class OriginalTachyonCreditsLmdEffectsPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertCommon(OriginalItemReferences p, int row, int type, int fieldCount, int id,
        string name, string category, string description, int mass, int buy, int sell, bool sellSentinel)
    {
        Assert.Equal("ITM/Rogue_mp.itm", p.SourceFile);
        Assert.Equal(row, p.RowNumber);
        Assert.Equal("v57", p.VersionToken);
        Assert.Equal(type, p.RecordType);
        Assert.Equal(fieldCount, p.FieldCount);
        Assert.Equal(fieldCount, p.Fields.Count);
        Assert.Equal(id, p.Id);
        Assert.Equal(name, p.Name);
        Assert.Equal(category, p.Category);
        Assert.Equal(description, p.Description);
        Assert.Equal((7, mass), (p.Mass.FieldIndex, p.Mass.Value));
        Assert.Equal((8, buy), (p.Buy.FieldIndex, p.Buy.Value));
        Assert.Equal((15, sell), (p.Sell.FieldIndex, p.Sell.Value));
        Assert.Equal(sellSentinel, p.Sell.IsNegativeSentinel);
        Assert.Null(p.ExchangeLogicCopy);
        Assert.Null(p.ExchangeTargetSkill);
        Assert.Null(p.ExchangeTargetHull);
        Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Equal(fieldCount, p.NamedFields.Count + p.UnnamedFieldIndices.Count);
    }

    private static void AssertNoLogic(OriginalItemReferences p)
    {
        Assert.Equal("", p.LogicRaw);
        Assert.Empty(p.SkillReferences);
        Assert.Empty(p.PercentReferences);
    }

    private static void AssertRaw(OriginalItemReferences p, params (int Index, string Raw)[] fields)
    {
        foreach (var (index, raw) in fields)
            Assert.Equal(raw, p.Fields[index].RawText);
    }

    private static void AssertAssetPairs(OriginalItemReferences p,
        params (int Index, string Archive, string Member, int[] Trailing)[] expected)
    {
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
        Assert.Equal(p.AssetPairs.Count(a => !a.IsNone),
            p.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    private static void AssertReverse(OriginalItemReferences p,
        params (string Kind, int Row, int? Field, int? RecId, string Name, string Detail)[] expected)
    {
        Assert.Equal(expected.Length, p.ReverseReferences.Count);
        foreach (var (r, e) in p.ReverseReferences.Zip(expected))
        {
            Assert.Equal(e.Kind, r.Kind);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal(e.Row, r.Row);
            Assert.Equal(e.Field, r.FieldIndex);
            Assert.Equal(e.RecId, r.RecordId);
            Assert.Equal(e.Name, r.RecordName);
            Assert.Equal(e.Detail, r.Detail);
        }
        Assert.Empty(p.VehicleReferences);
    }

    [RequiresOriginalAssetsFact]
    public void TachyonRocketsRow83()
    {
        var p = Resolve(2007);
        AssertCommon(p, 83, 4, 31, 2007, "Tachyon Rockets", "Ammo-Rocket/Missile",
            "Rockets for the Tachyon Rocket Launcher.", 0, 65, 50, false);
        AssertNoLogic(p);
        AssertRaw(p, (13, "-12"), (20, "0"));
        Assert.Null(p.AmmoItemRaw);
        Assert.Null(p.ExplodeItemRaw);
        Assert.Null(p.Chain);
        Assert.Null(p.EventString);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        AssertAssetPairs(p, (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }));
        AssertReverse(p, (OriginalItemReverseKinds.AmmoOf, 67, 31, 1006, "Tachyon Rocket Launcher", "f[31]=2007"));
    }

    [RequiresOriginalAssetsFact]
    public void KrandaziteCreditsRow84()
    {
        var p = Resolve(17);
        AssertCommon(p, 84, 1, 53, 17, "Krandazite Credits", "Resources", "", 0, 0, -1, true);
        AssertNoLogic(p);
        AssertRaw(p, (13, "0"), (20, "0"), (31, "    80"));
        Assert.Null(p.AmmoItemRaw);
        Assert.Null(p.ExplodeItemRaw);
        Assert.Null(p.Chain);
        Assert.Null(p.EventString);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        AssertAssetPairs(p, (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }));
        AssertReverse(p);
    }

    [RequiresOriginalAssetsFact]
    public void TelleriumCreditsRow85()
    {
        var p = Resolve(18);
        AssertCommon(p, 85, 1, 53, 18, "Tellerium Credits", "Resources", "", 0, 0, -1, true);
        AssertNoLogic(p);
        AssertRaw(p, (13, "0"), (20, "0"), (31, "    55"));
        Assert.Null(p.AmmoItemRaw);
        Assert.Null(p.ExplodeItemRaw);
        Assert.Null(p.Chain);
        Assert.Null(p.EventString);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        AssertAssetPairs(p, (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }));
        AssertReverse(p);
    }

    [RequiresOriginalAssetsFact]
    public void LightMassDriverRow86()
    {
        var p = Resolve(1028);
        AssertCommon(p, 86, 6, 227, 1028, "Light Mass Driver", "Cannon",
            "37mm DPU Mass Driver. Fires in small bursts.", 0, 2500, 1500, false);
        Assert.Equal("2|8|15|16", p.LogicRaw);
        Assert.Equal(new[] { 2, 8, 15, 16 }, p.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(new[] { "Asp", "Hornet", "Excelsior", "Ravager" }, p.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(p.PercentReferences);
        AssertRaw(p, (13, "-1"), (20, "5"), (31, "    2000"), (94, "1000"), (101, "2400"), (142, "0"), (147, "\"\""));
        Assert.Equal(2000, p.AmmoItemRaw!.Value.Value);
        Assert.Equal(0, p.ExplodeItemRaw!.Value.Value);
        var chain = Assert.IsType<OriginalWeaponChain>(p.Chain);
        Assert.Equal(1028, chain.Launcher.Id);
        Assert.Equal(2000, chain.Ammo!.Id);
        Assert.False(chain.AmmoIsSelf);
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        Assert.True(p.EventString!.IsEmpty);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "TerranWeapons", "MassDriver", new[] { 0, 0, 0, 0, 0, 0 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "ExplosionEffects", "bullettrail2", new[] { 0, 0, 0, 0, -20, 0 }),
            (207, "Ebombs", "EBulletHitA", new[] { 0, 0, 5, 0, 0, 0 }),
            (215, "WeaponSounds", "gun5", new[] { 8, 0 }),
            (219, "WeaponSounds", "PBombC", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        AssertReverse(p,
            (OriginalItemReverseKinds.MultiItemEntryOf, 97, 97, 3006, "Dual Light Mass Drivers", "f[97]=1028"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 97, 103, 3006, "Dual Light Mass Drivers", "f[103]=1028"));
    }

    [RequiresOriginalAssetsFact]
    public void LargeExplosionRow88()
    {
        var p = Resolve(1034);
        AssertCommon(p, 88, 6, 227, 1034, "LargeExplosion", "Effects", "", 0, 0, 0, false);
        AssertNoLogic(p);
        AssertRaw(p, (13, "0"), (20, "0"), (31, "    0"), (94, "0"), (101, "0"), (142, "0"), (147, "\"\""));
        Assert.Equal(0, p.AmmoItemRaw!.Value.Value);
        Assert.Equal(0, p.ExplodeItemRaw!.Value.Value);
        var chain = Assert.IsType<OriginalWeaponChain>(p.Chain);
        Assert.Equal(1034, chain.Launcher.Id);
        Assert.Null(chain.Ammo);
        Assert.False(chain.AmmoIsSelf);
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        Assert.True(p.EventString!.IsEmpty);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (183, "Ebombs", "EBulletHitA", new[] { 0, 0, 0, 0, 0, 85 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (207, "ExplosionEffects", "bombhit2_", new[] { 100, -1, 0, 0, 0, 0 }),
            (215, "WeaponSounds", "explode2", new[] { 1, 0 }),
            (219, "None", "None", new[] { 0, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        AssertReverse(p,
            (OriginalItemReverseKinds.MultiItemEntryOf, 89, 169, 3004, "SpaceStationExplode", "f[169]=1034"));
    }

    [RequiresOriginalAssetsFact]
    public void SpaceStationExplodeRow89()
    {
        var p = Resolve(3004);
        AssertCommon(p, 89, 8, 193, 3004, "SpaceStationExplode", "Effects", "", 0, 0, 0, false);
        AssertNoLogic(p);
        AssertRaw(p, (13, "0"), (20, "0"), (31, "    0"), (94, "None"), (101, "0"), (142, "0"), (147, "0"));
        Assert.Null(p.AmmoItemRaw);
        Assert.Null(p.ExplodeItemRaw);
        Assert.Null(p.Chain);
        Assert.Null(p.EventString);
        var expected = new[] { 1002, 3001, 1003, 3001, 1029, 1030, 1031, 1032, 1008, 1009, 1010, 1012, 1034, 2008, 2008, 2008 };
        Assert.Equal(expected, p.MultiItemEntries.Select(m => m.ItemId));
        foreach (var entry in p.MultiItemEntries)
        {
            Assert.Equal(0, entry.DeltaX);
            Assert.Equal(0, entry.DeltaY);
            Assert.Equal(0, entry.DeltaZ);
            Assert.Equal(0, entry.DeltaAngle);
            Assert.Equal(0, entry.MultiLinkMode);
        }
        Assert.Empty(p.OtherTextFields);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (93, "None", "None", new[] { 4, 0, 1002, 0, 0, 0 }));
        AssertReverse(p);
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsAndValidResolveStillWorks()
    {
        Assert.Throws<KeyNotFoundException>(() => Resolve(999999));
        Assert.Equal(2007, Resolve(2007).Id);
    }
}
