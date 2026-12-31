using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F145-RT-F147: DeathOrbCannon (1014, row 74), Mega Moltor Bomb (1015, row 75) and
/// ClusterRocketLeftA (1016, row 76), resolved through the existing unmodified
/// <see cref="OriginalItemReferenceResolver"/>. Raw values only, exactly as stored: sell -1 is kept raw and flagged,
/// the f[20]-to-CFG held-category link and every raw field's meaning stay unresolved, and no BLO archive is read.
/// Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalDeathOrbMegaClusterLeftAPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertInt(OriginalItemReferences p, int index, int value) =>
        Assert.True(p.Item.Record.Int(index) == new OriginalInt(index, value, value < 0),
            $"{p.Name} f[{index}]: expected {value}, got f[{p.Item.Record.Int(index).FieldIndex}]={p.Item.Record.Int(index).Value}");

    private static void AssertCommon(OriginalItemReferences p, int row, int id, string name, string category,
        string description, int mass, int buy, int sell, string logicRaw, int f13, int f20)
    {
        Assert.Equal("ITM/Rogue_mp.itm", p.SourceFile);
        Assert.Equal(row, p.RowNumber);
        Assert.Equal("v57", p.VersionToken);
        Assert.Equal(6, p.RecordType);
        Assert.Equal(227, p.FieldCount);
        Assert.Equal(227, p.Fields.Count);
        Assert.Equal(id, p.Id);
        Assert.Equal(name, p.Name);
        Assert.Equal(category, p.Category);
        Assert.Equal(description, p.Description);
        Assert.Equal((7, mass), (p.Mass.FieldIndex, p.Mass.Value));
        Assert.Equal((8, buy), (p.Buy.FieldIndex, p.Buy.Value));
        Assert.Equal((15, sell), (p.Sell.FieldIndex, p.Sell.Value));
        Assert.Equal(logicRaw, p.LogicRaw);
        Assert.Equal(227, p.NamedFields.Count + p.UnnamedFieldIndices.Count);
        Assert.Null(p.ExchangeLogicCopy);
        Assert.Null(p.ExchangeTargetSkill);
        Assert.Null(p.ExchangeTargetHull);
        Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Equal("44800", p.Fields[17].Value);
        Assert.Equal("1", p.Fields[18].Value);
        AssertInt(p, 13, f13);
        AssertInt(p, 20, f20);
        AssertInt(p, 54, 150);
        AssertInt(p, 55, 150);
        AssertInt(p, 86, 1);
        AssertInt(p, 87, 1);
        AssertInt(p, 93, 10000);
        AssertInt(p, 103, 1000);
        AssertInt(p, 104, 0);
        AssertInt(p, 105, 1000);
        AssertInt(p, 110, 2000);
        AssertInt(p, 174, 2);
        Assert.Equal(0, p.AmmoItemRaw!.Value.Value);
        Assert.Equal(0, p.ExplodeItemRaw!.Value.Value);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        Assert.Empty(p.VehicleReferences);
        var chain = Assert.IsType<OriginalWeaponChain>(p.Chain);
        Assert.Equal(id, chain.Launcher.Id);
        Assert.Null(chain.Ammo);
        Assert.False(chain.AmmoIsSelf);
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        var eventString = Assert.IsType<OriginalEventScript>(p.EventString);
        Assert.True(eventString.IsEmpty);
        Assert.Equal("", p.Fields[147].Value);
    }

    private static void AssertDistinguishing(OriginalItemReferences p, int blockValue,
        int f94, int f97, int f98, int f101, int f108, int f115, int f116,
        int f155, int f156, int f157, int f159, int f160, int f161, int f171, int f172, int f173)
    {
        for (var i = 36; i <= 51; i++) AssertInt(p, i, blockValue);
        AssertInt(p, 94, f94);
        AssertInt(p, 97, f97);
        AssertInt(p, 98, f98);
        AssertInt(p, 101, f101);
        AssertInt(p, 108, f108);
        AssertInt(p, 115, f115);
        AssertInt(p, 116, f116);
        AssertInt(p, 155, f155);
        AssertInt(p, 156, f156);
        AssertInt(p, 157, f157);
        AssertInt(p, 159, f159);
        AssertInt(p, 160, f160);
        AssertInt(p, 161, f161);
        AssertInt(p, 171, f171);
        AssertInt(p, 172, f172);
        AssertInt(p, 173, f173);
    }

    private static void AssertHeldCategory(OriginalItemReferences p, int constant, OriginalHeldCategoryLimit? limit)
    {
        var held = Assert.IsType<OriginalItemHeldCategoryCandidate>(p.HeldCategory);
        Assert.Equal(new OriginalInt(20, constant, constant < 0), held.CategoryConstant);
        Assert.Equal(limit, held.Limit);
    }

    private static void AssertAssetPairs(OriginalItemReferences p,
        params (int Index, string Archive, string Member, int[] Trailing)[] expected)
    {
        Assert.Equal(11, expected.Length);
        Assert.Equal(expected.Length, p.AssetPairs.Count);
        foreach (var (pair, e) in p.AssetPairs.Zip(expected))
        {
            Assert.Equal(e.Index, pair.FirstFieldIndex);
            Assert.Equal(e.Archive, pair.Archive);
            Assert.Equal(e.Member, pair.Member);
            Assert.Equal(e.Trailing, pair.TrailingInts.Select(t => t.Value));
            Assert.Equal(e.Index + 2, pair.TrailingInts.First().FieldIndex);
            Assert.Equal(e.Index + 1 + e.Trailing.Length, pair.LastFieldIndex);
            Assert.Equal(e.Archive == "None" && e.Member == "None", pair.IsNone);
        }
        Assert.Equal(5, p.AssetPairs.Count(a => !a.IsNone));
        AssertUnresolved(p, expected);
    }

    private static void AssertUnresolved(OriginalItemReferences p,
        (int Index, string Archive, string Member, int[] Trailing)[] expected)
    {
        Assert.Equal(6, p.Unresolved.Count);
        var held = Assert.Single(p.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, held.FieldIndex);
        Assert.Equal(p.Fields[20].Value, held.Raw);
        var blo = p.Unresolved.Where(u => u.Kind == "BloMember").ToList();
        Assert.Equal(5, blo.Count);
        Assert.Equal(new[] { 184, 200, 208, 216, 220 }, blo.Select(u => u.FieldIndex!.Value));
        foreach (var u in blo)
        {
            var pair = expected.Single(e => e.Index + 1 == u.FieldIndex!.Value);
            Assert.Equal($"{pair.Archive},{pair.Member}", u.Raw);
        }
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
    }

    private static readonly (int Index, string Archive, string Member, int[] Trailing)[] DeathOrbPairs =
    [
        (23, "None", "None", [0, 0, 0, 0, 0, 0]),
        (71, "None", "None", [0, 0, 0, 0, 0, 0]),
        (79, "None", "None", [0, 0, 0, 0, 0, 1]),
        (175, "None", "None", [24, 1, 0, 0, 0, 0]),
        (183, "Ebombs", "EnergyBombI", [0, 0, 10, 5, 0, 0]),
        (191, "None", "None", [0, 0, 0, 0, 0, 0]),
        (199, "Ebombs", "EBombTrail", [0, 0, 10, 5, 0, 50]),
        (207, "ExplosionEffects", "bombHit1_", [0, 0, 10, 5, 0, 0]),
        (215, "WeaponSounds", "ebomb1", [4, 0]),
        (219, "WeaponSounds", "ebomb4", [3, 0]),
        (223, "None", "None", [0, 0]),
    ];

    private static readonly (int Index, string Archive, string Member, int[] Trailing)[] MegaMoltorPairs =
    [
        (23, "None", "None", [0, 0, 0, 0, 0, 0]),
        (71, "None", "None", [0, 0, 0, 0, 0, 0]),
        (79, "None", "None", [0, 0, 0, 0, 0, 1]),
        (175, "None", "None", [24, 1, 0, 0, 0, 0]),
        (183, "GraziWeapons", "GraziMoltenBomb", [0, 0, 52, 0, -5, 25]),
        (191, "None", "None", [0, 0, 0, 0, 0, 0]),
        (199, "Ebombs", "EBombTrail", [0, 0, 52, 0, -5, 40]),
        (207, "ExplosionEffects", "DeathExplosion01_", [100, -1, 52, 0, -5, 0]),
        (215, "WeaponSounds", "bomb2", [4, 0]),
        (219, "WeaponSounds", "Explode1", [3, 0]),
        (223, "None", "None", [0, 0]),
    ];

    private static readonly (int Index, string Archive, string Member, int[] Trailing)[] ClusterLeftAPairs =
    [
        (23, "None", "None", [0, 0, 0, 0, 0, 0]),
        (71, "None", "None", [0, 0, 0, 0, 0, 0]),
        (79, "None", "None", [0, 0, 0, 0, 0, 1]),
        (175, "None", "None", [24, 1, 0, 0, 0, 0]),
        (183, "TerranWeapons", "MissileB", [0, 0, 20, 5, 0, 0]),
        (191, "None", "None", [0, 0, 0, 0, 0, 0]),
        (199, "ExplosionEffects", "contrail3", [0, 0, 20, -5, -5, 50]),
        (207, "ExplosionEffects", "canonXplosionSm", [0, 0, 20, 0, 0, 80]),
        (215, "WeaponSounds", "missile1", [4, 0]),
        (219, "WeaponSounds", "Explode1", [3, 0]),
        (223, "None", "None", [0, 0]),
    ];

    [RequiresOriginalAssetsFact]
    public void DeathOrbCannonRow74()
    {
        var p = Resolve(1014);
        AssertCommon(p, 74, 1014, "DeathOrbCannon", "SpecialEffects", "", 1000, 0, -1, "!%1", -1, 6);
        Assert.True(p.Sell.IsNegativeSentinel);
        Assert.Empty(p.SkillReferences);
        Assert.Equal([1], p.PercentReferences);
        AssertDistinguishing(p, 0, 0, 0, 0, 3500, 56, 0, 0, 0, 0, 0, 150, 20000, 0, 150, 750000, 0);
        AssertHeldCategory(p, 6, new OriginalHeldCategoryLimit(6, 2977, 1, 2978, -1));
        AssertAssetPairs(p, DeathOrbPairs);
        AssertReverse(p);
    }

    [RequiresOriginalAssetsFact]
    public void MegaMoltorBombRow75()
    {
        var p = Resolve(1015);
        AssertCommon(p, 75, 1015, "Mega Moltor Bomb", "Energy Bomb Projectors",
            "Heavy Grazi Energy Bomb. Since it requires a Moltor Energy Core to charge from this is only available to Grazi Vessels.",
            0, 7500, 5500, "9", -1, 6);
        Assert.False(p.Sell.IsNegativeSentinel);
        var skill = Assert.Single(p.SkillReferences);
        Assert.Equal(9, skill.SkillId);
        Assert.Equal("Zap'Pir", skill.Hull!.Name);
        Assert.Empty(p.PercentReferences);
        AssertDistinguishing(p, 450000, 1000, 0, 0, 2100, 56, 0, 0, 150, 20000, 5000, 0, 0, 0, 150, 850000, 0);
        AssertHeldCategory(p, 6, new OriginalHeldCategoryLimit(6, 2977, 1, 2978, -1));
        AssertAssetPairs(p, MegaMoltorPairs);
        AssertReverse(p);
    }

    [RequiresOriginalAssetsFact]
    public void ClusterRocketLeftARow76()
    {
        var p = Resolve(1016);
        AssertCommon(p, 76, 1016, "ClusterRocketLeftA", "ChildProjectiles", "", 1000, 0, -1, "", -1, 0);
        Assert.True(p.Sell.IsNegativeSentinel);
        Assert.Empty(p.SkillReferences);
        Assert.Empty(p.PercentReferences);
        AssertDistinguishing(p, 350000, -550, 0, -3, 3200, 10, 20, 0, 56, 4000, 3000, 0, 0, 0, 56, 300000, 0);
        AssertHeldCategory(p, 0, null);
        AssertAssetPairs(p, ClusterLeftAPairs);
        AssertReverse(p, (OriginalItemReverseKinds.MultiItemEntryOf, 80, 97, 3003,
            "Cluster Rocket Launcher", "f[97]=1016"));
    }

    [RequiresOriginalAssetsFact]
    public void AllThreeShareTheCommonRawFields()
    {
        foreach (var (id, row, name) in new[] { (1014, 74, "DeathOrbCannon"), (1015, 75, "Mega Moltor Bomb"), (1016, 76, "ClusterRocketLeftA") })
        {
            var p = Resolve(id);
            Assert.Equal(row, p.RowNumber);
            Assert.Equal(name, p.Name);
            Assert.Equal("ITM/Rogue_mp.itm", p.SourceFile);
            Assert.Equal("v57", p.VersionToken);
            Assert.Equal("44800", p.Fields[17].Value);
            Assert.Equal("1", p.Fields[18].Value);
            AssertInt(p, 54, 150);
            AssertInt(p, 55, 150);
            AssertInt(p, 86, 1);
            AssertInt(p, 87, 1);
            AssertInt(p, 93, 10000);
            AssertInt(p, 103, 1000);
            AssertInt(p, 104, 0);
            AssertInt(p, 105, 1000);
            AssertInt(p, 110, 2000);
            AssertInt(p, 174, 2);
            Assert.Equal(0, p.AmmoItemRaw!.Value.Value);
            Assert.Equal(0, p.ExplodeItemRaw!.Value.Value);
            Assert.True(p.EventString!.IsEmpty);
            Assert.Equal("", p.Fields[147].Value);
            Assert.Empty(p.MultiItemEntries);
            Assert.Empty(p.OtherTextFields);
            Assert.Empty(p.VehicleReferences);
            Assert.Null(p.ExchangeLogicCopy);
            Assert.Null(p.ExchangeTargetSkill);
            Assert.Null(p.ExchangeTargetHull);
        }
    }

    [RequiresOriginalAssetsFact]
    public void SellNegativeSentinelOnlyFor1014And1016()
    {
        Assert.True(Resolve(1014).Sell.IsNegativeSentinel);
        Assert.Equal(-1, Resolve(1014).Sell.Value);
        Assert.False(Resolve(1015).Sell.IsNegativeSentinel);
        Assert.Equal(5500, Resolve(1015).Sell.Value);
        Assert.True(Resolve(1016).Sell.IsNegativeSentinel);
        Assert.Equal(-1, Resolve(1016).Sell.Value);
    }

    [RequiresOriginalAssetsFact]
    public void SkillLogicDistinguishesTheThreeRows()
    {
        var deathOrb = Resolve(1014);
        Assert.Equal("!%1", deathOrb.LogicRaw);
        Assert.Empty(deathOrb.SkillReferences);
        Assert.Equal([1], deathOrb.PercentReferences);

        var mega = Resolve(1015);
        Assert.Equal("9", mega.LogicRaw);
        Assert.Equal([9], mega.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Zap'Pir"], mega.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(mega.PercentReferences);

        var cluster = Resolve(1016);
        Assert.Equal("", cluster.LogicRaw);
        Assert.Empty(cluster.SkillReferences);
        Assert.Empty(cluster.PercentReferences);
    }

    [RequiresOriginalAssetsFact]
    public void HeldCategoryCandidatesMatchTheCfgRowOnlyForConstant6()
    {
        AssertHeldCategory(Resolve(1014), 6, new OriginalHeldCategoryLimit(6, 2977, 1, 2978, -1));
        AssertHeldCategory(Resolve(1015), 6, new OriginalHeldCategoryLimit(6, 2977, 1, 2978, -1));
        AssertHeldCategory(Resolve(1016), 0, null);
        foreach (var id in new[] { 1014, 1015, 1016 })
            Assert.Single(Resolve(id).Unresolved, u => u.Kind == "HeldCategoryMapping" && u.FieldIndex == 20);
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferencesAreEmptyExceptClusterRocketLeftA()
    {
        Assert.Empty(Resolve(1014).ReverseReferences);
        Assert.Empty(Resolve(1015).ReverseReferences);
        AssertReverse(Resolve(1016), (OriginalItemReverseKinds.MultiItemEntryOf, 80, 97, 3003,
            "Cluster Rocket Launcher", "f[97]=1016"));
    }

    [RequiresOriginalAssetsFact]
    public void TheThreeIdsAreDistinctRows()
    {
        var rows = new[] { 1014, 1015, 1016 }.Select(Resolve).ToList();
        Assert.Equal([74, 75, 76], rows.Select(p => p.RowNumber));
        Assert.Equal([1014, 1015, 1016], rows.Select(p => p.Id));
        Assert.Equal(3, rows.Select(p => p.Name).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void MixedValidAndInvalidIdsKeepValidRowsReadable()
    {
        foreach (var id in new[] { 1014, 999999, 1015, 0, 1016, -1, 1014 })
        {
            if (id is 1014 or 1015 or 1016) Assert.Equal(id, Resolve(id).Id);
            else Assert.Throws<KeyNotFoundException>(() => Resolve(id));
        }
        Assert.Equal("DeathOrbCannon", Resolve(1014).Name);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolveReturnsEqualRawValuesInDistinctObjects()
    {
        var first = Resolve(1015);
        var second = Resolve(1015);
        Assert.False(ReferenceEquals(first, second));
        Assert.False(ReferenceEquals(first.AssetPairs, second.AssetPairs));
        Assert.Equal(first.Name, second.Name);
        Assert.Equal(first.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member)),
            second.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member)));
        Assert.Equal(first.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)),
            second.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
        // Out of order: resolving the other rows first does not change the repeated row.
        _ = Resolve(1016);
        _ = Resolve(1014);
        Assert.Equal(11, Resolve(1015).AssetPairs.Count);
        Assert.Equal(6, Resolve(1015).Unresolved.Count);
    }

    [RequiresOriginalAssetsFact]
    public void InvalidBoundaryIdsThrowInsteadOfReturningAnotherRow()
    {
        foreach (var id in new[] { int.MinValue, -1, 0, 999999, int.MaxValue })
            Assert.Throws<KeyNotFoundException>(() => Resolve(id));
        Assert.Equal(1014, Resolve(1014).Id);
        Assert.Equal(1016, Resolve(1016).Id);
    }
}
