using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F034: CFG/rogue.cfg [Arena] ExitSpectatorLogic (line 40) parsed and evaluated through the existing
/// OriginalCfg loader. The value is read from the pinned original CFG, not copied as a literal.
/// Evaluator semantics beyond this Or-chain remain inferred (see OriginalSkillLogic); this pins only the
/// loaded value, its parsed shape, round-trip, and the twelve-ID evaluation. Asset test: Skipped without assets.
/// </summary>
public sealed class OriginalSkillLogicExitSpectatorTests
{
    private const string ExpectedRaw = "(1|2|3|4|5|6|8|9|10|11|15|16)";
    private static readonly int[] Listed = [1, 2, 3, 4, 5, 6, 8, 9, 10, 11, 15, 16];

    private static CfgEntry Entry()
    {
        var cfg = OriginalCfg.LoadRogue(OriginalAssets.Root!);
        return cfg.Section("Arena").Find("ExitSpectatorLogic")
            ?? throw new OriginalDataException("CFG [Arena] has no key 'ExitSpectatorLogic'.");
    }

    [RequiresOriginalAssetsFact]
    public void PinnedEntryIsLine40WithExactRawValue()
    {
        var e = Entry();
        Assert.Equal(40, e.LineNumber);
        Assert.Equal("ExitSpectatorLogic", e.Key);
        Assert.Equal(ExpectedRaw, e.Value);
        Assert.Equal("ExitSpectatorLogic=" + ExpectedRaw, e.RawLine);
    }

    [RequiresOriginalAssetsFact]
    public void ParsedShapeIsGroupWrappingOrChainOfTwelveSkills()
    {
        var node = OriginalSkillLogic.Parse(Entry().Value);
        Assert.Equal(ExpectedRaw, node.ToString());
        var group = Assert.IsType<SkillLogicGroup>(node);
        var chain = Assert.IsType<SkillLogicChain>(group.Inner);
        Assert.Equal(12, chain.Terms.Count);
        Assert.Equal(11, chain.Ops.Count);
        Assert.All(chain.Ops, op => Assert.Equal(SkillLogicOp.Or, op));
        Assert.Equal(Listed, chain.Terms.Select(t => Assert.IsType<SkillLogicSkill>(t).SkillId));
    }

    [RequiresOriginalAssetsFact]
    public void EvaluatesTrueForEachSingleListedSkill()
    {
        var node = OriginalSkillLogic.Parse(Entry().Value);
        foreach (var id in Listed)
            Assert.True(node.Evaluate(s => s == id, _ => false), $"skill {id} should allow exit");
    }

    [RequiresOriginalAssetsFact]
    public void EvaluatesFalseForEmptyAndNonListedOnlySets()
    {
        var node = OriginalSkillLogic.Parse(Entry().Value);
        Assert.False(node.Evaluate(_ => false, _ => false));
        foreach (var id in new[] { 0, 7, 12, 13, 14, 17, 100 })
            Assert.False(node.Evaluate(s => s == id, _ => false), $"skill {id} alone should not allow exit");
        Assert.False(node.Evaluate(s => s is 7 or 12 or 14, _ => false));
    }

    [RequiresOriginalAssetsFact]
    public void ResultIsIndependentOfPercentRef()
    {
        var node = OriginalSkillLogic.Parse(Entry().Value);
        foreach (var percent in new Func<int, bool>[] { _ => true, _ => false })
        {
            Assert.True(node.Evaluate(s => s == 16, percent));
            Assert.False(node.Evaluate(_ => false, percent));
            Assert.False(node.Evaluate(s => s == 7, percent));
        }
    }
}
