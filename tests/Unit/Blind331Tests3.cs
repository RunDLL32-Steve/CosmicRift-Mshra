using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind331By6dde48e82
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int F(OriginalItemReferences m, int index)
    {
        Assert.Equal(index, m.Fields[index].Index);
        return int.Parse(m.Fields[index].Value, CultureInfo.InvariantCulture);
    }

    private static void AssertRange(OriginalItemReferences m, int start, int count, int expected)
    {
        for (var i = start; i < start + count; i++)
            Assert.Equal(expected, F(m, i));
    }

    private static void AssertAssetPairs(
        OriginalItemReferences m,
        (int First, string Archive, string Member, string Ints)[] expected,
        int lastFieldIndex,
        int expectedUnresolved)
    {
        Assert.Equal(expected, m.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
        Assert.Equal(lastFieldIndex, m.AssetPairs[^1].LastFieldIndex);
        foreach (var pair in m.AssetPairs.Where(a => !a.IsNone))
        {
            var blo = Assert.Single(m.Unresolved, u => u.Kind == "BloMember" && u.FieldIndex == pair.FirstFieldIndex + 1);
            Assert.Equal($"{pair.Archive},{pair.Member}", blo.Raw);
        }
        Assert.Equal(expectedUnresolved, m.Unresolved.Count);
        Assert.Equal(1, m.Unresolved.Count(u => u.Kind == "HeldCategoryMapping"));
        Assert.Equal(expected.Count(a => a.Archive != "None"), m.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void BeamRows1040And1043EmptyChainAndEvent()
    {
        foreach (var id in new[] { 1040, 1043 })
        {
            var m = Of(id);
            Assert.Equal((31, 0), (m.AmmoItemRaw!.Value.FieldIndex, m.AmmoItemRaw.Value.Value));
            Assert.Equal((142, 0), (m.ExplodeItemRaw!.Value.FieldIndex, m.ExplodeItemRaw.Value.Value));
            var chain = Assert.IsType<OriginalWeaponChain>(m.Chain);
            Assert.Equal(id, chain.Launcher.Id);
            Assert.Null(chain.Ammo);
            Assert.False(chain.AmmoIsSelf);
            Assert.Empty(chain.Children);
            Assert.Empty(chain.ChildEntries);
            var eventString = Assert.IsType<OriginalEventScript>(m.EventString);
            Assert.True(eventString.IsEmpty);
            Assert.Empty(m.MultiItemEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void BeamRows1040And1043HaveNoReverseReferences()
    {
        foreach (var id in new[] { 1040, 1043 })
        {
            var m = Of(id);
            Assert.Empty(m.ReverseReferences);
            Assert.Empty(m.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void HelCannon1040AssetPairs()
    {
        AssertAssetPairs(Of(1040), [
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
        ], 226, 5);
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeam1043AssetPairs()
    {
        AssertAssetPairs(Of(1043), [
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
        ], 226, 5);
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011RawFieldsAndTenEntries()
    {
        var m = Of(3011);
        Assert.Equal(0, F(m, 11));
        Assert.Equal(0, F(m, 12));
        Assert.Equal(3, F(m, 14));
        AssertRange(m, 31, 21, 0);
        Assert.Equal(50, F(m, 54));
        Assert.Equal(30, F(m, 55));
        Assert.Equal(-1, F(m, 56));
        Assert.Equal(0, F(m, 58));
        Assert.Equal(0, F(m, 59));
        Assert.Equal(0, F(m, 60));
        Assert.Equal(0, F(m, 61));
        Assert.Equal(0, F(m, 66));
        Assert.Equal(1, F(m, 86));
        Assert.Equal(1, F(m, 87));
        Assert.Equal("None", m.Fields[93].Value);
        Assert.Equal("None", m.Fields[94].Value);
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.Chain);
        Assert.Null(m.EventString);
        Assert.Equal(10, m.MultiItemEntries.Count);
        foreach (var entry in m.MultiItemEntries)
        {
            Assert.Equal(1057, entry.ItemId);
            Assert.Equal(new[] { 1057, 0, 0, 0, 0, 0 }, entry.RawFields);
            Assert.Equal("Shard Piece", entry.Item!.Name);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011ExactlyTwoExplodeChildReverseReferences()
    {
        var m = Of(3011);
        Assert.Equal(2, m.ReverseReferences.Count);
        Assert.Equal(
            (OriginalItemReverseKinds.ExplodeChildOf, "ITM/Rogue_mp.itm", 56, (int?)142, (int?)1056, "Shard Mine", "f[142]=3011"),
            (m.ReverseReferences[0].Kind, m.ReverseReferences[0].SourceFile, m.ReverseReferences[0].Row,
             m.ReverseReferences[0].FieldIndex, m.ReverseReferences[0].RecordId, m.ReverseReferences[0].RecordName, m.ReverseReferences[0].Detail));
        Assert.Equal(
            (OriginalItemReverseKinds.ExplodeChildOf, "ITM/Rogue_mp.itm", 102, (int?)142, (int?)1050, "Shrapnel Missile Launcher", "f[142]=3011"),
            (m.ReverseReferences[1].Kind, m.ReverseReferences[1].SourceFile, m.ReverseReferences[1].Row,
             m.ReverseReferences[1].FieldIndex, m.ReverseReferences[1].RecordId, m.ReverseReferences[1].RecordName, m.ReverseReferences[1].Detail));
        Assert.DoesNotContain(m.ReverseReferences, r => r.Kind is OriginalItemReverseKinds.MultiItemEntryOf or OriginalItemReverseKinds.AmmoOf or OriginalItemReverseKinds.HullDropItem or OriginalItemReverseKinds.EventItemName);
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011AssetPairsAllNone()
    {
        var m = Of(3011);
        AssertAssetPairs(m, [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (93, "None", "None", "0, 0, 1057, 0, 0, 0"),
        ], 100, 1);
        Assert.All(m.AssetPairs, a => Assert.True(a.IsNone));
        Assert.DoesNotContain(m.Unresolved, u => u.Kind == "BloMember");
        Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
    }

    [RequiresOriginalAssetsFact]
    public void UnknownId999999ThrowsAndResolverUnchanged()
    {
        var resolver = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var ex = Assert.Throws<KeyNotFoundException>(() => resolver.Resolve(999999));
        Assert.Equal("No original item with id 999999.", ex.Message);
        var m = resolver.Resolve(1040);
        Assert.Equal(99, m.RowNumber);
        Assert.Equal(1040, m.Id);
        Assert.Equal("HEL Cannon", m.Name);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolveReturnsIndependentEqualPins()
    {
        var first = Of(1040);
        var second = Of(1040);
        var shards = Of(3011);

        Assert.Equal(99, first.RowNumber);
        Assert.Equal(99, second.RowNumber);
        Assert.Equal(227, first.FieldCount);
        Assert.Equal(227, second.FieldCount);
        Assert.Equal(11, first.AssetPairs.Count);
        Assert.Equal(11, second.AssetPairs.Count);
        Assert.Empty(first.ReverseReferences);
        Assert.Empty(second.ReverseReferences);
        Assert.Equal(5, first.Unresolved.Count);
        Assert.Equal(5, second.Unresolved.Count);
        Assert.False(ReferenceEquals(first.AssetPairs, second.AssetPairs));
        Assert.False(ReferenceEquals(first.Unresolved, second.Unresolved));
        Assert.Equal(
            first.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))),
            second.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
        Assert.Equal(
            first.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)),
            second.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)));

        Assert.Equal(101, shards.RowNumber);
        Assert.Equal(157, shards.FieldCount);
        Assert.Equal(10, shards.MultiItemEntries.Count);
    }
}
