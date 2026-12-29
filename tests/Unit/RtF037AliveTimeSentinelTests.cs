using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F037: <see cref="OriginalShipPhysics.LifetimeSeconds"/> reads plain lifetimes only, so it refuses a negative
/// <c>aliveTime</c> (f[110]) instead of taking its absolute value. The sign's native meaning is open; the weapon store's
/// RECONSTRUCTED reading (that long, then it explodes) belongs to <see cref="OriginalWeaponBuilder"/>.
/// Asset-free synthetic pin: the real MIRV row is covered only by the asset-gated
/// <c>G10ProjectileUnitTests.SentinelsAndStillProjectilesAreRefusedNotRead</c>.
/// </summary>
public sealed class RtF037AliveTimeSentinelTests
{
    private static OriginalProjectile SyntheticProjectileWithAliveTime(int aliveTime)
    {
        var fields = Enumerable.Repeat("0", ItmProjectileFields.ProjectileFieldCount).ToArray();
        fields[ItmFields.RecordType] = "6";
        fields[1] = OriginalItemCatalog.SupportedVersion;
        fields[ItmProjectileFields.AliveTime] = aliveTime.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var bytes = System.Text.Encoding.UTF8.GetBytes(string.Join(",", fields));
        return OriginalProjectile.Of(OriginalItemCatalog.FromRecords(RawRecordReader.Parse(bytes, "synthetic.itm")).Items.Single());
    }

    [Fact]
    public void NegativeAliveTimeIsRefusedNotReadAsAbsoluteValue()
    {
        // -65 is the MIRV Missile Launcher / BioMissile Storm value.
        var projectile = SyntheticProjectileWithAliveTime(-65);
        Assert.Equal(-65, projectile.AliveTime.Value);

        var exception = Assert.Throws<OriginalDataException>(() => OriginalShipPhysics.LifetimeSeconds(projectile));
        Assert.Contains("-65", exception.Message);
        Assert.Contains("aliveTime", exception.Message);
    }

    [Fact]
    public void PositiveAliveTimeKeepsTickConversion()
    {
        // 550 is the Plasma Cannon value (ITM row 1, id 1004): 550 ticks at 100 ticks/second.
        var projectile = SyntheticProjectileWithAliveTime(550);
        Assert.Equal(5.5, OriginalShipPhysics.LifetimeSeconds(projectile), 3);
    }
}
