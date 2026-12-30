using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Pins <see cref="OriginalHeldCategoryLimit.Allows"/> against the real CFG [HeldCategory] values for
/// categories 2, 5 and 15 (card 94, RT-F033). Synthetic parser input only; no original assets required.
/// </summary>
public sealed class OriginalHeldCategoryAllowsTests
{
    private static IReadOnlyList<OriginalHeldCategoryLimit> Limits()
    {
        // 2 = -1/-1, 5 = 1/-1 and 15 = 2/50 are the real CFG values. The other categories are filled with -1/-1, which is not what the CFG has for all of them.
        var values = Enumerable.Range(1, 30).ToDictionary(
            i => i, i => i switch
            {
                2 => (-1, -1),
                5 => (1, -1),
                15 => (2, 50),
                _ => (-1, -1),
            });
        var text = "[HeldCategory]\r\n" + string.Concat(Enumerable.Range(1, 30).Select(i =>
            $"Limit{i}={values[i].Item1}\r\nExtendedLimit{i}={values[i].Item2}\r\n"));
        return OriginalHeldCategoryLimit.All(OriginalCfg.Parse(text, "t.cfg"));
    }

    [Fact]
    public void Category15UsesLimitInNormalModeAndExtendedLimitInExtendedMode()
    {
        var limits = Limits();
        Assert.True(OriginalHeldCategoryLimit.Allows(15, 1, limits, false));
        Assert.False(OriginalHeldCategoryLimit.Allows(15, 2, limits, false));
        Assert.True(OriginalHeldCategoryLimit.Allows(15, 49, limits, true));
        Assert.False(OriginalHeldCategoryLimit.Allows(15, 50, limits, true));
    }

    [Fact]
    public void Category5ExtendedLimitMinusOneIsUnlimited()
    {
        var limits = Limits();
        Assert.True(OriginalHeldCategoryLimit.Allows(5, 0, limits, false));
        Assert.False(OriginalHeldCategoryLimit.Allows(5, 1, limits, false));
        Assert.True(OriginalHeldCategoryLimit.Allows(5, 999, limits, true));
    }

    [Fact]
    public void Category2LimitMinusOneIsUnlimitedInBothModes()
    {
        var limits = Limits();
        Assert.True(OriginalHeldCategoryLimit.Allows(2, 999, limits, false));
        Assert.True(OriginalHeldCategoryLimit.Allows(2, 999, limits, true));
    }

    [Fact]
    public void UnknownCategoryThrows()
    {
        Assert.Throws<OriginalDataException>(() => OriginalHeldCategoryLimit.Allows(99, 0, Limits(), false));
        Assert.Throws<OriginalDataException>(() => OriginalHeldCategoryLimit.Allows(99, 0, Limits(), true));
    }
}
