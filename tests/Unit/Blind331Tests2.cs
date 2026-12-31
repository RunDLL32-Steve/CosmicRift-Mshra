using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind331Byf00998e82
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int IntAt(OriginalItemReferences r, int index) =>
        int.Parse(r.Fields[index].Value, CultureInfo.InvariantCulture);

    private static void AssertInt(OriginalItemReferences r, int index, int expected) =>
        Assert.Equal(expected, IntAt(r, index));

    private static void AssertRange(OriginalItemReferences r, int first, int last, int expected)
    {
        for (var i = first; i <= last; i++)
            Assert.Equal(expected, IntAt(r, i));
    }

    private static void AssertAssetPairs(
        OriginalItemReferences r,
        (int First, string Archive, string Member, string Ints)[] expected,
        int lastFieldIndex)
    {
        Assert.Equal(expected.Length, r.AssetPairs.Count);
        Assert.Equal(
            expected.Select(e => (e.First, e.Archive, e.Member, e.Ints)),
            r.AssetPairs.Select(a => (
                a.FirstFieldIndex, a.Archive, a.Member,
                string.Join(", ", a.TrailingInts.Select(i => i.Value.ToString(CultureInfo.InvariantCulture))))));
        Assert.Equal(lastFieldIndex, r.AssetPairs[^1].LastFieldIndex);
        foreach (var pair in r.AssetPairs.Where(a => !a.IsNone))
        {
            var u = Assert.Single(r.Unresolved, x => x.Kind == "BloMember" && x.FieldIndex == pair.FirstFieldIndex + 1);
            Assert.Equal($"{pair.Archive},{pair.Member}", u.Raw);
        }
    }

    [RequiresOriginalAssetsFact]
    public void BeamRows1040And1043EmptyChainAndEvent()
    {
        foreach (var id in new[] { 1040, 1043 })
        {
            var r = Of(id);
            Assert.Equal((31, 0), (r.AmmoItemRaw!.Value.FieldIndex, r.AmmoItemRaw.Value.Value));
            Assert.Equal((142, 0), (r.ExplodeItemRaw!.Value.FieldIndex, r.ExplodeItemRaw.Value.Value));
            Assert.NotNull(r.Chain);
            var chain = r.Chain!;
            Assert.Equal(id, chain.Launcher.Id);
            Assert.Null(chain.Ammo);
            Assert.False(chain.AmmoIsSelf);
            Assert.Empty(chain.Children);
            Assert.Empty(chain.ChildEntries);
            Assert.NotNull(r.EventString);
            Assert.True(r.EventString!.IsEmpty);
            Assert.Empty(r.MultiItemEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void BeamRows1040And1043HaveNoReverseReferences()
    {
        foreach (var id in new[] { 1040, 1043 })
        {
            var r = Of(id);
            Assert.Empty(r.ReverseReferences);
            Assert.Empty(r.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void HelCannon1040AssetPairs()
    {
        var r = Of(1040);
        AssertAssetPairs(r, new (int, string, string, string)[]
        {
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "None", "None", "0, 0, 0, 0, 0, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "WeaponEffects", "BeamTrailSML", "0, 0, 15, 20, 0, 15"),
            (207, "ExplosionEffects", "bombhit2c", "0, 0, 15, 20, 0, 0"),
            (215, "WeaponSounds2", "EnergyWeaponB", "4, 0"),
            (219, "WeaponSounds", "PBombC", "3, 0"),
            (223, "None", "None", "0, 0"),
        }, 226);
        Assert.Equal(5, r.Unresolved.Count);
        Assert.Equal(1, r.Unresolved.Count(u => u.Kind == "HeldCategoryMapping"));
        Assert.Equal(4, r.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeam1043AssetPairs()
    {
        var r = Of(1043);
        AssertAssetPairs(r, new (int, string, string, string)[]
        {
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "None", "None", "0, 0, 0, 0, 0, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "WeaponEffects", "BeamTrailMDM", "0, 0, 70, 20, 0, 15"),
            (207, "ExplosionEffects", "laserHit3_", "0, 0, 20, 20, 0, 0"),
            (215, "WeaponSounds2", "EnergyWeaponA", "4, 0"),
            (219, "WeaponSounds", "ebomb2", "3, 0"),
            (223, "None", "None", "0, 0"),
        }, 226);
        Assert.Equal(5, r.Unresolved.Count);
        Assert.Equal(1, r.Unresolved.Count(u => u.Kind == "HeldCategoryMapping"));
        Assert.Equal(4, r.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011RawFieldsAndTenEntries()
    {
        var r = Of(3011);
        AssertInt(r, 11, 0); AssertInt(r, 12, 0); AssertInt(r, 13, 0); AssertInt(r, 14, 3);
        AssertRange(r, 31, 51, 0);
        AssertInt(r, 54, 50); AssertInt(r, 55, 30); AssertInt(r, 56, -1);
        AssertInt(r, 58, 0); AssertInt(r, 59, 0); AssertInt(r, 60, 0); AssertInt(r, 61, 0); AssertInt(r, 66, 0);
        AssertInt(r, 86, 1); AssertInt(r, 87, 1);
        Assert.Equal("None", r.Fields[93].Value);
        Assert.Equal("None", r.Fields[94].Value);
        Assert.Null(r.AmmoItemRaw);
        Assert.Null(r.ExplodeItemRaw);
        Assert.Null(r.Chain);
        Assert.Null(r.EventString);
        Assert.Equal(10, r.MultiItemEntries.Count);
        foreach (var entry in r.MultiItemEntries)
        {
            Assert.Equal(1057, entry.ItemId);
            Assert.Equal(new[] { 1057, 0, 0, 0, 0, 0 }, entry.RawFields);
            Assert.NotNull(entry.Item);
            Assert.Equal("Shard Piece", entry.Item!.Name);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011ExactlyTwoExplodeChildReverseReferences()
    {
        var r = Of(3011);
        OriginalItemReverseReference[] expected =
        [
            new(OriginalItemReverseKinds.ExplodeChildOf, "ITM/Rogue_mp.itm", 56, 142, 1056, "Shard Mine", "f[142]=3011"),
            new(OriginalItemReverseKinds.ExplodeChildOf, "ITM/Rogue_mp.itm", 102, 142, 1050, "Shrapnel Missile Launcher", "f[142]=3011"),
        ];
        Assert.Equal(expected, r.ReverseReferences);
        Assert.DoesNotContain(r.ReverseReferences, x => x.Kind is
            OriginalItemReverseKinds.MultiItemEntryOf or OriginalItemReverseKinds.AmmoOf or
            OriginalItemReverseKinds.HullDropItem or OriginalItemReverseKinds.EventItemName);
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011AssetPairsAllNone()
    {
        var r = Of(3011);
        AssertAssetPairs(r, new (int, string, string, string)[]
        {
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (93, "None", "None", "0, 0, 1057, 0, 0, 0"),
        }, 100);
        Assert.All(r.AssetPairs, a => Assert.True(a.IsNone));
        Assert.Single(r.Unresolved);
        Assert.Equal("HeldCategoryMapping", r.Unresolved[0].Kind);
    }

    [RequiresOriginalAssetsFact]
    public void UnknownId999999ThrowsAndResolverUnchanged()
    {
        var resolver = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var ex = Assert.Throws<KeyNotFoundException>(() => resolver.Resolve(999999));
        Assert.Equal("No original item with id 999999.", ex.Message);
        var after = resolver.Resolve(1040);
        Assert.Equal((99, 1040, "HEL Cannon"), (after.RowNumber, after.Id, after.Name));
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolveReturnsIndependentEqualPins()
    {
        var first = Of(1040);
        var second = Of(1040);
        foreach (var r in new[] { first, second })
        {
            Assert.Equal(99, r.RowNumber);
            Assert.Equal(227, r.FieldCount);
            Assert.Equal(11, r.AssetPairs.Count);
            Assert.Empty(r.ReverseReferences);
            Assert.Equal(5, r.Unresolved.Count);
        }
        Assert.NotSame(first.AssetPairs, second.AssetPairs);
        Assert.NotSame(first.Unresolved, second.Unresolved);
        var shards = Of(3011);
        Assert.Equal((101, 157, 10), (shards.RowNumber, shards.FieldCount, shards.MultiItemEntries.Count));
    }
}
