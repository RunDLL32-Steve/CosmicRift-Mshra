using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracles for RT-F105 "ChunkA" (ITM/Rogue_mp.itm row 30, id 1002) and RT-F106 "ChunkB" (row 31, id 1003),
/// resolved with the reusable RT-F076 <see cref="OriginalItemReferenceResolver"/> (not modified), viewed with
/// <see cref="OriginalProjectile.Of"/> and built with <see cref="OriginalWeaponBuilder.Weapon(OriginalItem, bool)"/>.
/// Values come from an independent read of the pinned file. Data/reference clause only: nothing here spawns,
/// fires or damages, and the RT-F105/F106 boxes stay open. Field names that come from the InfantryOnline
/// emulator parser are upstream-parser names, not original-executable evidence. Asset tests are Skipped without assets.
/// </summary>
public sealed class OriginalChunkTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Chunk(int id) => Resolver.Value.Resolve(id);

    private static void AssertReferenceRecord(OriginalItemReferences m, int row, int id, string name)
    {
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(6, m.RecordType);
        Assert.Equal(227, m.FieldCount);
        Assert.Equal(227, m.Fields.Count);
        Assert.Equal(id, m.Id);
        Assert.Equal(name, m.Name);
        Assert.Equal("Effects", m.Category);
        Assert.Equal("", m.Description);
        Assert.Equal("", m.LogicRaw);
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, 0), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, 0), (m.Sell.FieldIndex, m.Sell.Value));
    }

    [RequiresOriginalAssetsFact]
    public void ChunkAReferenceRecord()
    {
        AssertReferenceRecord(Chunk(1002), 30, 1002, "ChunkA");
    }

    [RequiresOriginalAssetsFact]
    public void ChunkBReferenceRecord()
    {
        AssertReferenceRecord(Chunk(1003), 31, 1003, "ChunkB");
    }

    private static void AssertProjectileRaw(OriginalItemReferences m, int inheritedSpeed, int muzzleVelocity)
    {
        var p = OriginalProjectile.Of(m.Item);
        Assert.Equal((54, 50), (p.FireDelay.FieldIndex, p.FireDelay.Value));
        Assert.Equal((94, inheritedSpeed), (p.InheritedSpeed.FieldIndex, p.InheritedSpeed.Value));
        Assert.Equal((101, muzzleVelocity), (p.MuzzleVelocity.FieldIndex, p.MuzzleVelocity.Value));
        Assert.Equal((104, 4), (p.BounceCount.FieldIndex, p.BounceCount.Value));
        Assert.Equal((108, 0), (p.ProximityRadius.FieldIndex, p.ProximityRadius.Value));
        Assert.Equal((110, -300), (p.AliveTime.FieldIndex, p.AliveTime.Value));
        Assert.True(p.AliveTime.IsNegativeSentinel);
        Assert.Equal((115, 10), (p.InactiveTime.FieldIndex, p.InactiveTime.Value));
        Assert.Equal((116, 0), (p.DamageMode.FieldIndex, p.DamageMode.Value));
        Assert.Equal((131, 0), (p.MaxLivePerPlayer.FieldIndex, p.MaxLivePerPlayer.Value));
        Assert.Equal((142, 0), (p.ExplodeItem.FieldIndex, p.ExplodeItem.Value));
    }

    [RequiresOriginalAssetsFact]
    public void ChunkAProjectileRawFields()
    {
        AssertProjectileRaw(Chunk(1002), 1250, 900);
    }

    [RequiresOriginalAssetsFact]
    public void ChunkBProjectileRawFields()
    {
        AssertProjectileRaw(Chunk(1003), 1500, 1200);
    }

    private static void AssertDamageRaws(OriginalItemReferences m)
    {
        var r = m.Item.Record;
        Assert.Equal(16, r.Int(151).Value);
        Assert.Equal(5000, r.Int(152).Value);
        Assert.Equal(3000, r.Int(153).Value);
        Assert.Equal(56, r.Int(171).Value);
        Assert.Equal(250000, r.Int(172).Value);
        // f[173] (energy-drain outer) is 0 in the pinned rows; the card's stated DrainOuter 250.0 was wrong.
        Assert.Equal(0, r.Int(173).Value);
    }

    [RequiresOriginalAssetsFact]
    public void ChunkADamageRawFields()
    {
        AssertDamageRaws(Chunk(1002));
    }

    [RequiresOriginalAssetsFact]
    public void ChunkBDamageRawFields()
    {
        AssertDamageRaws(Chunk(1003));
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(1002)]
    [InlineData(1003)]
    public void BlastWeaponMatchesRawDamageFields(int id)
    {
        var weapon = OriginalWeaponBuilder.Weapon(Chunk(id).Item, blast: true);
        Assert.Equal(5.0f, weapon.Damage);
        Assert.Equal(250.0f, weapon.ShieldDrain!.Value);
        var blast = weapon.Blast;
        Assert.NotNull(blast);
        Assert.Equal(16, blast.HullRadius);
        Assert.Equal(3.0f, blast.HullOuter);
        Assert.Equal(56, blast.DrainRadius);
        Assert.Equal(0.0f, blast.DrainOuter);
        Assert.True(blast.HurtsOwner);
    }
}
