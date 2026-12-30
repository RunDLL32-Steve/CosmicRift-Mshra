using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F130–F135: ITM/Rogue_mp.itm rows 55–60 (ids 1041 D-Cannon, 1056 Shard Mine,
/// 1057 Shard Piece, 1025 Shrapnel Piece, 1060 Skithzar ClusterSchrap, 1075 Tetron Bomb), resolved with the
/// existing reusable RT-F076 <see cref="OriginalItemReferenceResolver"/> (not modified). Every value is raw from
/// the pinned file (111614 bytes, SHA-256 dd85dea54055108ec7c2996716c430a49c815baa937d36bc2a0a9b09b68334c7):
/// no field is scaled or interpreted, sell -1 stays a flagged sentinel, f[20] is only an unproven
/// held-category candidate, and the BLO archives/members are not read. Nothing here fires, spawns, damages,
/// shops or persists; the boxes stay open pending native/operational acceptance. Asset tests are Skipped
/// without original assets.
/// </summary>
public sealed class OriginalDCannonShardTetronTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int F(OriginalItemReferences m, int index) => int.Parse(m.Fields[index].Value, CultureInfo.InvariantCulture);

    private static int[] Fs(OriginalItemReferences m, int start, int count) => Enumerable.Range(start, count).Select(i => F(m, i)).ToArray();

    private static void AssertCommonIdentity(OriginalItemReferences m, int row, int id, string name, string category, string description, int mass, int buy, int sell)
    {
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(6, m.RecordType);
        Assert.Equal(227, m.FieldCount);
        Assert.Equal(227, m.Fields.Count);
        Assert.Equal(id, m.Id);
        Assert.Equal(name, m.Name);
        Assert.Equal(category, m.Category);
        Assert.Equal(description, m.Description);
        Assert.Equal((7, mass), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, buy), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, sell), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.Equal(sell < 0, m.Sell.IsNegativeSentinel);
        Assert.Equal("", m.Fields[147].Value);
        Assert.True(m.EventString!.IsEmpty);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.Equal(227, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
        Assert.Equal(Of(1004).NamedFields.Keys.Order(), m.NamedFields.Keys.Order());
        Assert.Empty(m.OtherTextFields);
    }

    private static void AssertLogic(OriginalItemReferences m, string raw, int[] skillIds, string[]? hullNames, int[] percents)
    {
        Assert.Equal(raw, m.LogicRaw);
        Assert.Equal(skillIds, m.SkillReferences.Select(r => r.SkillId));
        if (hullNames is not null)
            Assert.Equal(hullNames, m.SkillReferences.Select(r => r.Hull!.Name));
        Assert.Equal(percents, m.PercentReferences);
    }

    private static void AssertHeldCategory(OriginalItemReferences m, int constant, (int CategoryId, int Limit, int ExtendedLimit, int LimitLine)? limit)
    {
        var h = m.HeldCategory!;
        Assert.Equal((20, constant), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        if (limit is { } expected)
        {
            Assert.Equal((expected.CategoryId, expected.Limit, expected.ExtendedLimit, expected.LimitLine),
                (h.Limit!.CategoryId, h.Limit.Limit, h.Limit.ExtendedLimit, h.Limit.LimitLine));
        }
        else
        {
            Assert.Null(h.Limit);
        }
        var u = Assert.Single(m.Unresolved, x => x.Kind == "HeldCategoryMapping");
        Assert.Equal(20, u.FieldIndex);
        Assert.Equal(constant.ToString(CultureInfo.InvariantCulture), u.Raw);
        Assert.Contains("not established", u.Reason);
    }

    // f[36], f[54], f[94], f[97], f[98], f[101], f[103], f[104], f[110], f[115], f[116], f[151..153], f[155..157], f[159..161], f[171..173]
    private static void AssertRawFields(OriginalItemReferences m, int f36, int f54, int f94, int f97, int f98, int f101, int f103, int f104, int f110, int f115, int f116,
        int[] f151, int[] f155, int[] f159, int[] f171)
    {
        Assert.Equal(f36, F(m, 36));
        Assert.Equal(f54, F(m, 54));
        Assert.Equal(f94, F(m, 94));
        Assert.Equal(f97, F(m, 97));
        Assert.Equal(f98, F(m, 98));
        Assert.Equal(f101, F(m, 101));
        Assert.Equal(f103, F(m, 103));
        Assert.Equal(f104, F(m, 104));
        Assert.Equal(f110, F(m, 110));
        Assert.Equal(f115, F(m, 115));
        Assert.Equal(f116, F(m, 116));
        Assert.Equal(f151, Fs(m, 151, 3));
        Assert.Equal(f155, Fs(m, 155, 3));
        Assert.Equal(f159, Fs(m, 159, 3));
        Assert.Equal(f171, Fs(m, 171, 3));
    }

    private static void AssertAmmoExplode(OriginalItemReferences m, int ammo, int explode)
    {
        Assert.Equal((31, ammo), (m.AmmoItemRaw!.Value.FieldIndex, m.AmmoItemRaw.Value.Value));
        Assert.Equal((142, explode), (m.ExplodeItemRaw!.Value.FieldIndex, m.ExplodeItemRaw.Value.Value));
    }

    private static void AssertNoChain(OriginalItemReferences m)
    {
        Assert.NotNull(m.Chain);
        Assert.Null(m.Chain!.Ammo);
        Assert.False(m.Chain.AmmoIsSelf);
        Assert.Empty(m.Chain.Children);
        Assert.Empty(m.Chain.ChildEntries);
    }

    private static void AssertAssetPairs(OriginalItemReferences m, (int First, string Archive, string Member, string Ints)[] expected, int nonNone)
    {
        Assert.Equal(expected, m.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
        Assert.Equal(11, m.AssetPairs.Count);
        Assert.Equal(nonNone, m.AssetPairs.Count(a => !a.IsNone));
        Assert.Equal(226, m.AssetPairs[^1].LastFieldIndex);
        // every non-None pair is an unresolved BloMember, in AssetPairs order, as "<Archive>,<Member>"
        Assert.Equal(expected.Where(e => e.Archive != "None").Select(e => $"{e.Archive},{e.Member}"),
            m.Unresolved.Where(x => x.Kind == "BloMember").Select(x => x.Raw));
        // exactly one HeldCategoryMapping plus the BloMember entries: nothing else is unresolved
        Assert.Equal(nonNone + 1, m.Unresolved.Count);
        Assert.Equal(1, m.Unresolved.Count(x => x.Kind == "HeldCategoryMapping"));
        Assert.Equal(nonNone, m.Unresolved.Count(x => x.Kind == "BloMember"));
    }

    // ---------- RT-F130: row 55, id 1041, D-Cannon ----------

    [RequiresOriginalAssetsFact]
    public void DCannonIdentityLogicAndHeldCategory()
    {
        var m = Of(1041);
        AssertCommonIdentity(m, 55, 1041, "D-Cannon", "Cannon", "Grazi Energy Cannon", 0, 5000, 2000);
        AssertLogic(m, "(5|6|9|10)!%1", [5, 6, 9, 10], ["Rak'Kir", "Rip'Pir", "Zap'Pir", "Zag'Gir"], [1]);
        AssertHeldCategory(m, 5, (5, 1, -1, 2975));
    }

    [RequiresOriginalAssetsFact]
    public void DCannonRawFields()
    {
        AssertRawFields(Of(1041), 60000, 25, 1000, 0, 0, 2200, 1000, 1, 550, 0, 2,
            [0, 0, 0], [0, 0, 0], [10, 5000, 2000], [10, 266000, 266000]);
    }

    [RequiresOriginalAssetsFact]
    public void DCannonHasNoChainAndOnlyFourStartLoadoutReverseReferences()
    {
        var m = Of(1041);
        AssertAmmoExplode(m, 0, 0);
        AssertNoChain(m);
        var rev = m.ReverseReferences;
        Assert.Equal(4, rev.Count);
        Assert.All(rev, r =>
        {
            Assert.Equal(OriginalItemReverseKinds.EventItemName, r.Kind);
            Assert.Equal("VEH/Rogue.veh", r.SourceFile);
            Assert.Equal(129, r.FieldIndex);
            Assert.StartsWith("addinv=D-Cannon", r.Detail);
        });
        Assert.Equal([(23, 2005, "Rak'Kir"), (24, 2006, "Rip'Pir"), (25, 2008, "Zap'Pir"), (26, 2009, "Zag'Gir")],
            rev.Select(r => (r.Row, r.RecordId!.Value, r.RecordName)));
    }

    [RequiresOriginalAssetsFact]
    public void DCannonAssetPairs()
    {
        AssertAssetPairs(Of(1041), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "Ebombs", "EbulletA", "0, 0, 0, 0, 0, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "bullettrail2", "0, 0, 0, 0, -20, 0"),
            (207, "Ebombs", "EBulletHitA", "0, 0, 0, 0, 0, 0"),
            (215, "WeaponSounds", "gun4", "8, 0"),
            (219, "WeaponSounds", "PBombC", "3, 0"),
            (223, "None", "None", "0, 0"),
        ], 5);
    }

    // ---------- RT-F131: row 56, id 1056, Shard Mine ----------

    [RequiresOriginalAssetsFact]
    public void ShardMineIdentityLogicAndHeldCategory()
    {
        var m = Of(1056);
        AssertCommonIdentity(m, 56, 1056, "Shard Mine", "Space Mines",
            "A rather large explosive mine that used by the Terran Race.  Upon detonation a large number of hyper velocity projectiles are spewed in all directions causing a great deal of kinetic energy damage.",
            0, 50, 50);
        AssertLogic(m, "(2|8|15|16)&!%1", [2, 8, 15, 16], ["Asp", "Hornet", "Excelsior", "Ravager"], [1]);
        AssertHeldCategory(m, 7, (7, 1, -1, 2979));
    }

    [RequiresOriginalAssetsFact]
    public void ShardMineRawFields()
    {
        AssertRawFields(Of(1056), 0, 125, 0, 0, 0, 0, 1000, 0, 6000, 0, 0,
            [0, 0, 0], [150, 20000, 5000], [0, 0, 0], [150, 750000, 0]);
    }

    [RequiresOriginalAssetsFact]
    public void ShardMineIsSelfAmmoAndChainsThroughShardsToTenShardPieces()
    {
        var m = Of(1056);
        AssertAmmoExplode(m, 1056, 3011);
        var chain = m.Chain!;
        Assert.Equal(1056, chain.Ammo!.Id);
        Assert.True(chain.AmmoIsSelf);
        var child = Assert.Single(chain.Children);
        Assert.Equal((101, 8, 3011, "Shards"), (child.RowNumber, child.RecordType, child.Id, child.Name));
        Assert.Equal(10, chain.ChildEntries.Count);
        Assert.All(chain.ChildEntries, e =>
        {
            Assert.Equal(1057, e.ItemId);
            Assert.Equal([1057, 0, 0, 0, 0, 0], e.RawFields);
        });
        // the only reverse reference is the self-ammo entry on its own row
        var rev = Assert.Single(m.ReverseReferences);
        Assert.Equal((OriginalItemReverseKinds.AmmoOf, "ITM/Rogue_mp.itm", 56, 31, 1056, "Shard Mine", "self"),
            (rev.Kind, rev.SourceFile, rev.Row, rev.FieldIndex!.Value, rev.RecordId!.Value, rev.RecordName, rev.Detail));
    }

    [RequiresOriginalAssetsFact]
    public void ShardMineAssetPairs()
    {
        AssertAssetPairs(Of(1056), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "0, 0, 0, 0, 0, 0"),
            (183, "TerranWeapons", "ShardMine", "0, 0, 55, 0, -5, 300"),
            (191, "None", "None", "24, 0, 0, 0, 0, 0"),
            (199, "None", "None", "0, 0, 0, 0, 0, 0"),
            (207, "ExplosionEffects", "bombHit0_", "0, 0, 55, 0, 0, 0"),
            (215, "WeaponSounds", "mine3", "2, 0"),
            (219, "WeaponSounds", "explode2", "3, 0"),
            (223, "None", "None", "2, 0"),
        ], 4);
    }

    // ---------- RT-F132: row 57, id 1057, Shard Piece ----------

    [RequiresOriginalAssetsFact]
    public void ShardPieceIdentityLogicAndHeldCategory()
    {
        var m = Of(1057);
        AssertCommonIdentity(m, 57, 1057, "Shard Piece", "ChildProjectiles", "", 1000, 0, -1);
        AssertLogic(m, "", [], null, []);
        AssertHeldCategory(m, 0, null);
    }

    [RequiresOriginalAssetsFact]
    public void ShardPieceRawFields()
    {
        AssertRawFields(Of(1057), 0, 25, 0, 0, 359, 2000, 1000, 20, 700, 20, 2,
            [0, 0, 0], [10, 5000, 2000], [0, 0, 0], [10, 320000, 320000]);
    }

    [RequiresOriginalAssetsFact]
    public void ShardPieceHasNoChainAndIsListedTenTimesByShards()
    {
        var m = Of(1057);
        AssertAmmoExplode(m, 0, 0);
        AssertNoChain(m);
        var rev = m.ReverseReferences;
        Assert.Equal(10, rev.Count);
        Assert.All(rev, r =>
        {
            Assert.Equal(OriginalItemReverseKinds.MultiItemEntryOf, r.Kind);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal(101, r.Row);
            Assert.Equal(3011, r.RecordId);
            Assert.Equal("Shards", r.RecordName);
            Assert.Equal($"f[{r.FieldIndex!.Value}]=1057", r.Detail);
        });
        Assert.Equal(Enumerable.Range(0, 10).Select(k => 97 + 6 * k), rev.Select(r => r.FieldIndex!.Value));
    }

    [RequiresOriginalAssetsFact]
    public void ShardPieceAssetPairs()
    {
        AssertAssetPairs(Of(1057), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "TerranWeapons", "MassDriver", "0, 0, 50, 0, 0, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "bullettrail2", "0, 0, 0, -65, -20, 0"),
            (207, "Ebombs", "EBulletHitA", "0, 0, 50, 0, 10, 0"),
            (215, "None", "None", "3, 0"),
            (219, "WeaponSounds", "Explode0", "3, 0"),
            (223, "None", "None", "0, 0"),
        ], 4);
    }

    // ---------- RT-F133: row 58, id 1025, Shrapnel Piece ----------

    [RequiresOriginalAssetsFact]
    public void ShrapnelPieceIdentityLogicAndHeldCategory()
    {
        var m = Of(1025);
        AssertCommonIdentity(m, 58, 1025, "Shrapnel Piece", "BaseChild", "Basic shrapnel piece", 1000, 0, -1);
        AssertLogic(m, "", [], null, []);
        AssertHeldCategory(m, 0, null);
    }

    [RequiresOriginalAssetsFact]
    public void ShrapnelPieceRawFields()
    {
        AssertRawFields(Of(1025), 0, 25, 0, 0, 359, 3000, 1000, 1, 550, 10, 2,
            [10, 5000, 2000], [0, 0, 0], [0, 0, 0], [10, 250000, 250000]);
    }

    [RequiresOriginalAssetsFact]
    public void ShrapnelPieceHasNoChainAndNothingReferencesIt()
    {
        var m = Of(1025);
        AssertAmmoExplode(m, 0, 0);
        AssertNoChain(m);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void ShrapnelPieceAssetPairs()
    {
        AssertAssetPairs(Of(1025), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "Ebombs", "EbulletA", "0, 0, 25, 0, 0, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "bullettrail2", "0, 0, 25, 0, -20, 0"),
            (207, "Ebombs", "EBulletHitA", "0, 0, 25, 0, 0, 0"),
            (215, "None", "None", "3, 0"),
            (219, "WeaponSounds", "Explode0", "3, 0"),
            (223, "None", "None", "0, 0"),
        ], 4);
    }

    // ---------- RT-F134: row 59, id 1060, Skithzar ClusterSchrap ----------

    [RequiresOriginalAssetsFact]
    public void ClusterSchrapIdentityLogicAndHeldCategory()
    {
        var m = Of(1060);
        AssertCommonIdentity(m, 59, 1060, "Skithzar ClusterSchrap", "ChildProjectiles", "Basic shrapnel piece", 1000, 0, -1);
        AssertLogic(m, "", [], null, []);
        AssertHeldCategory(m, 0, null);
    }

    [RequiresOriginalAssetsFact]
    public void ClusterSchrapRawFields()
    {
        AssertRawFields(Of(1060), 0, 25, 0, 0, 359, 2500, 1000, 10, 550, 20, 2,
            [0, 0, 0], [0, 0, 0], [10, 3000, 1000], [10, 250000, 250000]);
    }

    [RequiresOriginalAssetsFact]
    public void ClusterSchrapHasNoChainAndIsListedTenTimesByClusterBurstChild()
    {
        var m = Of(1060);
        AssertAmmoExplode(m, 0, 0);
        AssertNoChain(m);
        var burst = Of(3009);
        Assert.Equal((115, 8, "Skithzar ClusterBurst-Child"), (burst.RowNumber, burst.RecordType, burst.Name));
        var rev = m.ReverseReferences;
        Assert.Equal(10, rev.Count);
        Assert.All(rev, r =>
        {
            Assert.Equal(OriginalItemReverseKinds.MultiItemEntryOf, r.Kind);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal(115, r.Row);
            Assert.Equal(3009, r.RecordId);
            Assert.Equal("Skithzar ClusterBurst-Child", r.RecordName);
            Assert.Equal($"f[{r.FieldIndex!.Value}]=1060", r.Detail);
        });
        Assert.Equal(Enumerable.Range(0, 10).Select(k => 97 + 6 * k), rev.Select(r => r.FieldIndex!.Value));
    }

    [RequiresOriginalAssetsFact]
    public void ClusterSchrapAssetPairs()
    {
        AssertAssetPairs(Of(1060), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "SkithzarWeapons", "SkithMiniMine", "0, 0, 0, 0, -5, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "bullettrail2", "0, 0, 0, 0, -20, 0"),
            (207, "Ebombs", "EBulletHitA", "0, 0, 25, 0, 0, 0"),
            (215, "None", "None", "3, 0"),
            (219, "WeaponSounds", "Explode0", "3, 0"),
            (223, "None", "None", "0, 0"),
        ], 4);
    }

    // ---------- RT-F135: row 60, id 1075, Tetron Bomb ----------

    [RequiresOriginalAssetsFact]
    public void TetronBombIdentityLogicAndHeldCategory()
    {
        var m = Of(1075);
        AssertCommonIdentity(m, 60, 1075, "Tetron Bomb", "Energy Bomb Projectors", "", 0, 7500, 5500);
        AssertLogic(m, "(3|9|16)&!%1", [3, 9, 16], ["Kragath", "Zap'Pir", "Ravager"], [1]);
        AssertHeldCategory(m, 6, (6, 1, -1, 2977));
    }

    [RequiresOriginalAssetsFact]
    public void TetronBombRawFields()
    {
        AssertRawFields(Of(1075), 450000, 100, 1000, 0, 0, 2300, 1000, 0, 2000, 0, 0,
            [0, 0, 0], [150, 20000, 5000], [0, 0, 0], [150, 750000, 0]);
    }

    [RequiresOriginalAssetsFact]
    public void TetronBombHasNoChainAndNothingReferencesIt()
    {
        var m = Of(1075);
        AssertAmmoExplode(m, 0, 0);
        AssertNoChain(m);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void TetronBombAssetPairs()
    {
        AssertAssetPairs(Of(1075), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "Ebombs", "EnergyBombE", "0, 0, 0, 0, 0, 30"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "purpletrail", "0, 0, 25, 10, -5, 50"),
            (207, "ExplosionEffects", "bombhit2_", "0, 0, 0, 0, 10, 0"),
            (215, "WeaponSounds", "ebomb4", "2, 0"),
            (219, "WeaponSounds", "explode2", "3, 0"),
            (223, "None", "None", "0, 0"),
        ], 5);
    }
}
