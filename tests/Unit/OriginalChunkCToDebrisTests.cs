using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle for RT-F107..RT-F111 (ChunkC, ChunkD, ChunkE, ChunkF and Debris; ITM/Rogue_mp.itm rows 32-36),
/// resolved with the reusable RT-F076 <see cref="OriginalItemReferenceResolver"/> and read through
/// <see cref="OriginalProjectile.Of(OriginalItem)"/>. Values come from a direct quote-aware read of the pinned file.
/// Data/reference clause only: nothing here spawns, fires or bounces these effects. Unnamed raw fields
/// (f[103], f[149], f[151..153], f[171], f[172], f[174]) are asserted as raw integers only; their meanings,
/// units and the -300 AliveTime trigger are not established. Field names from the InfantryOnline emulator
/// parser are upstream-parser names, not original-executable evidence. Asset tests are Skipped without assets.
/// </summary>
public sealed class OriginalChunkCToDebrisTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    // row, id, name, f[94] InheritedSpeed, f[101] MuzzleVelocity, f[103], f[104] BounceCount, f[110] AliveTime,
    // f[149], f[151], f[152], f[153], f[171], f[172], first asset-pair archive/member (f[183]/f[184])
    private static readonly (int Row, int Id, string Name, int InheritedSpeed, int MuzzleVelocity, int F103,
        int BounceCount, int AliveTime, int F149, int F151, int F152, int F153, int F171, int F172, string FirstPairArchive, string FirstPairMember)[] Rows =
    [
        (32, 1029, "ChunkC", 1400, 1000, 950, 4, -300, 1, 16, 5000, 3000, 56, 250000, "Debris", "ChunkC"),
        (33, 1030, "ChunkD", 1600, 800, 950, 4, -300, 1, 16, 5000, 3000, 56, 250000, "Debris", "ChunkD"),
        (34, 1031, "ChunkE", 1250, 1400, 950, 4, -300, 1, 16, 5000, 3000, 56, 250000, "Debris", "ChunkE"),
        (35, 1032, "ChunkF", 1300, 1100, 950, 4, -300, 1, 16, 5000, 3000, 56, 250000, "Debris", "ChunkF"),
        (36, 1008, "Debris", 1500, 1000, 1000, 0, 100, 0, 16, 1000, 0, 16, 100000, "Ebombs", "EBulletHitA"),
    ];

    private static void RawInt(OriginalItemReferences m, int index, int expected)
        => Assert.Equal((index, expected), (m.Item.Record.Int(index).FieldIndex, m.Item.Record.Int(index).Value));

    [RequiresOriginalAssetsFact]
    public void AllFiveRowsShareTheCommonRecordAndProjectileValues()
    {
        foreach (var e in Rows)
        {
            var m = Resolver.Value.Resolve(e.Id);
            Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
            Assert.Equal(e.Row, m.RowNumber);
            Assert.Equal("v57", m.VersionToken);
            Assert.Equal(6, m.RecordType);
            Assert.Equal(227, m.FieldCount);
            Assert.Equal(227, m.Fields.Count);
            Assert.Equal(e.Id, m.Id);
            Assert.Equal(e.Name, m.Name);
            Assert.Equal("Effects", m.Category);
            Assert.Equal("", m.Description);
            Assert.Equal("", m.LogicRaw);
            Assert.Empty(m.SkillReferences);
            Assert.Empty(m.PercentReferences);
            Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
            Assert.Equal((8, 0), (m.Buy.FieldIndex, m.Buy.Value));
            Assert.Equal((15, 0), (m.Sell.FieldIndex, m.Sell.Value));
            Assert.False(m.Sell.IsNegativeSentinel);
            var h = m.HeldCategory!;
            Assert.Equal((20, 0), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
            Assert.Null(h.Limit);
            Assert.Equal((31, 0), (m.AmmoItemRaw!.Value.FieldIndex, m.AmmoItemRaw.Value.Value));
            Assert.Equal((142, 0), (m.ExplodeItemRaw!.Value.FieldIndex, m.ExplodeItemRaw.Value.Value));
            RawInt(m, 102, 0);
            RawInt(m, 174, 2);

            var p = OriginalProjectile.Of(m.Item);
            Assert.Equal((54, 50), (p.FireDelay.FieldIndex, p.FireDelay.Value));
            Assert.Equal((94, e.InheritedSpeed), (p.InheritedSpeed.FieldIndex, p.InheritedSpeed.Value));
            Assert.Equal((101, e.MuzzleVelocity), (p.MuzzleVelocity.FieldIndex, p.MuzzleVelocity.Value));
            Assert.Equal((104, e.BounceCount), (p.BounceCount.FieldIndex, p.BounceCount.Value));
            Assert.Equal((110, e.AliveTime), (p.AliveTime.FieldIndex, p.AliveTime.Value));
            Assert.Equal((115, 10), (p.InactiveTime.FieldIndex, p.InactiveTime.Value));
            Assert.Equal((116, 0), (p.DamageMode.FieldIndex, p.DamageMode.Value));
            Assert.Equal((131, 0), (p.MaxLivePerPlayer.FieldIndex, p.MaxLivePerPlayer.Value));
            Assert.Equal((135, 0), (p.AntiRecharge.FieldIndex, p.AntiRecharge.Value));
            Assert.Equal((136, 0), (p.AntiFire.FieldIndex, p.AntiFire.Value));
            Assert.Equal((137, 0), (p.AntiThrust.FieldIndex, p.AntiThrust.Value));
            Assert.Equal((138, 0), (p.AntiRotate.FieldIndex, p.AntiRotate.Value));
            Assert.Equal((141, 0), (p.PreventPointBlank.FieldIndex, p.PreventPointBlank.Value));
            Assert.Equal((32, 0), (p.AmmoUsedPerShot.FieldIndex, p.AmmoUsedPerShot.Value));
            Assert.Equal((33, 0), (p.AmmoCapacity.FieldIndex, p.AmmoCapacity.Value));
            Assert.Equal((108, 0), (p.ProximityRadius.FieldIndex, p.ProximityRadius.Value));
            RawInt(m, 103, e.F103);
            RawInt(m, 149, e.F149);
            RawInt(m, 151, e.F151);
            RawInt(m, 152, e.F152);
            RawInt(m, 153, e.F153);
            RawInt(m, 171, e.F171);
            RawInt(m, 172, e.F172);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AssetPairsAreExactlyThePinnedNonNonePairsWithTheRestNone()
    {
        foreach (var e in Rows)
        {
            var m = Resolver.Value.Resolve(e.Id);
            Assert.Equal(11, m.AssetPairs.Count);
            var first = Assert.Single(m.AssetPairs, a => a.FirstFieldIndex == 183);
            Assert.Equal((183, e.FirstPairArchive, e.FirstPairMember), (first.FirstFieldIndex, first.Archive, first.Member));
            Assert.Equal([0, 0, 0, 0, 0, 85], first.TrailingInts.Select(i => i.Value).ToList());
            var second = Assert.Single(m.AssetPairs, a => a.FirstFieldIndex == 207);
            if (e.Id == 1008)
            {
                Assert.True(second.IsNone);
                Assert.Equal(1, m.AssetPairs.Count(a => !a.IsNone));
            }
            else
            {
                Assert.Equal((207, "ExplosionEffects", "bombXplosionSm"), (second.FirstFieldIndex, second.Archive, second.Member));
                Assert.Equal([0, 0, 0, 0, 0, 0], second.TrailingInts.Select(i => i.Value).ToList());
                Assert.Equal(2, m.AssetPairs.Count(a => !a.IsNone));
            }
            Assert.All(m.AssetPairs.Where(a => a.FirstFieldIndex is not 183 and not 207), a => Assert.True(a.IsNone));
        }
    }
}
