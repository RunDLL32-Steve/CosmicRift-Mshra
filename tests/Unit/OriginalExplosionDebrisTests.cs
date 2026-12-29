using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle for RT-F118..RT-F123: SkithzarExplosionDebris (ITM/Rogue_mp.itm row 43, id 3007), TerranExplosionDebris
/// (row 44, id 3000), SkithChunkA..D (rows 45-48, ids 1017-1020), resolved with the reusable RT-F076
/// <see cref="OriginalItemReferenceResolver"/> (not modified) plus raw VEH f[64] checks through
/// <see cref="OriginalVehicleCatalog"/>. Data/reference clause only: nothing here spawns, fires, damages or presents
/// anything, and no catalog/master box is ticked. Field names that come from the InfantryOnline emulator parser
/// (ammo, explode, deltaX/Y/Z/Angle, multiLinkMode) are upstream-parser names, not original-executable evidence.
/// The BLO archives and members are not read (queue C1); the LIO is not read (queue G6). Asset tests are Skipped
/// without the pinned assets.
/// </summary>
public sealed class OriginalExplosionDebrisTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static readonly Lazy<OriginalVehicleCatalog> Vehicles = new(() => OriginalVehicleCatalog.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int itemId) => Resolver.Value.Resolve(itemId);

    private static int Raw(OriginalItemReferences m, int index) => m.Item.Record.Int(index).Value;

    private static void AssertCommon(OriginalItemReferences m, int row, int type, int id, string name, int fieldCount)
    {
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(type, m.RecordType);
        Assert.Equal(fieldCount, m.FieldCount);
        Assert.Equal(fieldCount, m.Fields.Count);
        Assert.Equal(id, m.Id);
        Assert.Equal(name, m.Name);
        Assert.Equal("Effects", m.Category);
        Assert.Equal("", m.Description);
        Assert.Equal("", m.LogicRaw);
        Assert.Empty(m.SkillReferences);
        Assert.Empty(m.PercentReferences);
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, 0), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, 0), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.False(m.Sell.IsNegativeSentinel);
        Assert.NotNull(m.HeldCategory);
        Assert.Equal((20, 0), (m.HeldCategory!.CategoryConstant.FieldIndex, m.HeldCategory.CategoryConstant.Value));
        Assert.Null(m.HeldCategory.Limit);
        Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, m.Unresolved.Single(u => u.Kind == "HeldCategoryMapping").FieldIndex);
    }

    [RequiresOriginalAssetsFact]
    public void SkithzarExplosionDebrisEntriesAndAssetPairStarts()
    {
        var m = Resolve(3007);
        AssertCommon(m, 43, 8, 3007, "SkithzarExplosionDebris", 175);
        Assert.Equal([1017, 3001, 1018, 3001, 1019, 1020, 1017, 1018, 1008, 1009, 1010, 1012, 2008],
            m.MultiItemEntries.Select(e => e.ItemId));
        foreach (var entry in m.MultiItemEntries)
        {
            Assert.Equal(6, entry.RawFields.Count);
            Assert.Equal(entry.ItemId, entry.RawFields[0]);
            Assert.Equal([0, 0, 0, 0, 0], entry.RawFields.Skip(1));
            Assert.NotNull(entry.Item);
            Assert.Equal(entry.ItemId, entry.Item!.Id);
        }
        Assert.Equal([23, 71, 79, 93], m.AssetPairs.Select(a => a.FirstFieldIndex));
        Assert.All(m.AssetPairs, a => Assert.True(a.IsNone && a.Archive == "None" && a.Member == "None"));
        Assert.DoesNotContain(m.ReverseReferences,
            r => r.Kind is OriginalItemReverseKinds.AmmoOf or OriginalItemReverseKinds.ExplodeChildOf or OriginalItemReverseKinds.HullDropItem);
    }

    [RequiresOriginalAssetsFact]
    public void TerranExplosionDebrisEntriesAndAssetPairStarts()
    {
        var m = Resolve(3000);
        AssertCommon(m, 44, 8, 3000, "TerranExplosionDebris", 175);
        Assert.Equal([1002, 3001, 1003, 3001, 1029, 1030, 1031, 1032, 1008, 1009, 1010, 1012, 2008],
            m.MultiItemEntries.Select(e => e.ItemId));
        foreach (var entry in m.MultiItemEntries)
        {
            Assert.Equal(6, entry.RawFields.Count);
            Assert.Equal(entry.ItemId, entry.RawFields[0]);
            Assert.Equal([0, 0, 0, 0, 0], entry.RawFields.Skip(1));
            Assert.NotNull(entry.Item);
            Assert.Equal(entry.ItemId, entry.Item!.Id);
        }
        Assert.Equal([23, 71, 79, 93], m.AssetPairs.Select(a => a.FirstFieldIndex));
        Assert.All(m.AssetPairs, a => Assert.True(a.IsNone && a.Archive == "None" && a.Member == "None"));
        Assert.DoesNotContain(m.ReverseReferences,
            r => r.Kind is OriginalItemReverseKinds.AmmoOf or OriginalItemReverseKinds.ExplodeChildOf or OriginalItemReverseKinds.HullDropItem);
    }

    [RequiresOriginalAssetsFact]
    public void DebrisRowsDifferOnlyInIdNameAndFirstEightEntryIds()
    {
        var skithzar = Resolve(3007);
        var terran = Resolve(3000);
        // f[0..96] except id f[2] and name f[3]; f[97..144] are the first eight stride-6
        // entries (97, 103, 109, 115, 121, 127, 133, 139), whose ids differ;
        // f[145..174] are the remaining five entries and the tail.
        for (var i = 0; i <= 96; i++)
            if (i is not (2 or 3))
                Assert.True(skithzar.Fields[i].Value == terran.Fields[i].Value, $"f[{i}]");
        for (var i = 145; i < 175; i++)
            Assert.True(skithzar.Fields[i].Value == terran.Fields[i].Value, $"f[{i}]");
    }

    private static void AssertChunk(OriginalItemReferences m, int row, int id, string name, string debrisMember,
        int inheritedSpeed, int muzzleVelocity, int bounceSpeedRaw, int f113, int f114, int[] reverseFieldIndexes)
    {
        AssertCommon(m, row, 6, id, name, 227);
        Assert.Equal((31, 0), (m.AmmoItemRaw!.Value.FieldIndex, m.AmmoItemRaw.Value.Value));
        Assert.Equal((142, 0), (m.ExplodeItemRaw!.Value.FieldIndex, m.ExplodeItemRaw.Value.Value));
        Assert.NotNull(m.Chain);
        Assert.Null(m.Chain!.Ammo);
        Assert.False(m.Chain.AmmoIsSelf);
        Assert.Empty(m.Chain.Children);
        Assert.Empty(m.Chain.ChildEntries);
        Assert.True(m.EventString!.IsEmpty);
        Assert.Equal("", m.Fields[147].Value);
        Assert.Equal(50, Raw(m, 54));
        Assert.Equal(4, Raw(m, 104));
        Assert.Equal(-300, Raw(m, 110));
        Assert.Equal(10, Raw(m, 115));
        Assert.Equal([0, 0, 0, 0], [Raw(m, 135), Raw(m, 136), Raw(m, 137), Raw(m, 138)]);
        Assert.Equal(inheritedSpeed, Raw(m, 94));
        Assert.Equal(muzzleVelocity, Raw(m, 101));
        Assert.Equal(bounceSpeedRaw, Raw(m, 103));
        Assert.Equal(f113, Raw(m, 113));
        Assert.Equal(f114, Raw(m, 114));

        Assert.Equal([23, 71, 79, 175, 183, 191, 199, 207, 215, 219, 223],
            m.AssetPairs.Select(a => a.FirstFieldIndex));
        foreach (var pair in m.AssetPairs)
        {
            if (pair.FirstFieldIndex == 183)
            {
                Assert.Equal(("Debris", debrisMember), (pair.Archive, pair.Member));
                Assert.Equal([0, 0, 0, 0, 0, 85], pair.TrailingInts.Select(i => i.Value));
            }
            else if (pair.FirstFieldIndex == 207)
            {
                Assert.Equal(("ExplosionEffects", "bombXplosionSm"), (pair.Archive, pair.Member));
                Assert.Equal(6, pair.TrailingInts.Count);
                Assert.All(pair.TrailingInts, i => Assert.Equal(0, i.Value));
            }
            else
            {
                Assert.True(pair.IsNone, $"f[{pair.FirstFieldIndex}]");
            }
        }
        Assert.Equal([$"Debris,{debrisMember}", "ExplosionEffects,bombXplosionSm"],
            m.Unresolved.Where(u => u.Kind == "BloMember").Select(u => u.Raw));

        Assert.Equal(reverseFieldIndexes, m.ReverseReferences.Select(r => r.FieldIndex!.Value));
        Assert.All(m.ReverseReferences, r =>
        {
            Assert.Equal(OriginalItemReverseKinds.MultiItemEntryOf, r.Kind);
            Assert.Equal(43, r.Row);
            Assert.Equal(3007, r.RecordId);
            Assert.Equal("SkithzarExplosionDebris", r.RecordName);
        });
    }

    [RequiresOriginalAssetsFact]
    public void SkithChunkA() => AssertChunk(Resolve(1017), 45, 1017, "SkithChunkA", "SkithChunkA",
        1250, 900, 900, 500, 0, [97, 133]);

    [RequiresOriginalAssetsFact]
    public void SkithChunkB() => AssertChunk(Resolve(1018), 46, 1018, "SkithChunkB", "SKithChunkB",
        1500, 1200, 900, -400, 50, [109, 139]);

    [RequiresOriginalAssetsFact]
    public void SkithChunkC() => AssertChunk(Resolve(1019), 47, 1019, "SkithChunkC", "SkithChunkC",
        1400, 1000, 950, -600, 50, [121]);

    [RequiresOriginalAssetsFact]
    public void SkithChunkD() => AssertChunk(Resolve(1020), 48, 1020, "SkithChunkD", "SkithChunkD",
        1600, 800, 950, 500, 300, [127]);

    [RequiresOriginalAssetsFact]
    public void ChunkRowsDifferOnlyInIdNameAndPinnedRawFields()
    {
        var chunks = new[] { Resolve(1017), Resolve(1018), Resolve(1019), Resolve(1020) };
        // f[184] is the member text of the f[183] asset pair, not a numeric field.
        var differing = new HashSet<int> { 2, 3, 94, 101, 103, 113, 114, 184 };
        for (var a = 0; a < chunks.Length; a++)
            for (var b = a + 1; b < chunks.Length; b++)
                for (var i = 0; i < 227; i++)
                    if (!differing.Contains(i))
                        Assert.True(chunks[a].Fields[i].Value == chunks[b].Fields[i].Value, $"f[{i}] {chunks[a].Name} vs {chunks[b].Name}");
    }

    [RequiresOriginalAssetsFact]
    public void VehicleField64RawMapping()
    {
        (int hullId, string name, int field64)[] expected =
        [
            (2001, "Skithist", 3007),
            (2003, "Kragath", 3007),
            (2004, "Mastakith", 3007),
            (2010, "Tarthist", 3007),
            (2000, "Hornet", 3000),
            (2002, "Asp", 3000),
            (2005, "Rak'Kir", 3000),
            (2006, "Rip'Pir", 3000),
            (2008, "Zap'Pir", 3000),
            (2009, "Zag'Gir", 3000),
            (2011, "Excelsior", 3000),
            (2012, "Ravager", 3000),
        ];
        foreach (var (hullId, name, field64) in expected)
        {
            var hull = Vehicles.Value.ById(hullId);
            Assert.Equal(name, hull.Name);
            Assert.Equal(field64, hull.Record.Int(64).Value);
        }
    }
}
