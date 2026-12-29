using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F036: <see cref="OriginalWeaponBuilder.Weapon"/> maps raw ITM f[94] inheritedSpeed by absolute per-mille share.
/// A negative raw value keeps the same share as its magnitude and still inherits ship velocity; the sign stays in the raw value.
/// The 55% reading for -550 is NEW and the native launch formula is unvalidated, so this pins the builder only.
/// </summary>
public sealed class InheritedSpeedTests
{
    private static readonly Lazy<OriginalItemCatalog> Items = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    [RequiresOriginalAssetsTheory]
    // row, item id, name, raw f[94], expected share (whole-velocity rows use null)
    [InlineData(1, 1004, "Plasma Cannon", 1000, null)]
    [InlineData(141, 1069, "X-Laser", -550, 0.55)]
    [InlineData(153, 1073, "Laser Cannon", -550, 0.55)]
    public void InheritedSpeedMapsByAbsolutePerMilleShare(int row, int id, string name, int raw, double? share)
    {
        var item = Items.Value.Items.Single(i => i.RowNumber == row);
        Assert.Equal(id, item.Id);
        Assert.Equal(name, item.Name);

        var projectile = OriginalProjectile.Of(item);
        Assert.Equal(ItmProjectileFields.InheritedSpeed, projectile.InheritedSpeed.FieldIndex);
        Assert.Equal(raw, projectile.InheritedSpeed.Value);

        var weapon = OriginalWeaponBuilder.Weapon(item);
        Assert.True(weapon.InheritsShipVelocity);
        if (share is null)
        {
            Assert.Null(weapon.InheritedVelocityShare);
        }
        else
        {
            Assert.NotNull(weapon.InheritedVelocityShare);
            Assert.Equal(share.Value, (double)weapon.InheritedVelocityShare!.Value, 6);
        }
    }
}
