using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F034 pins for the two named ITM f[5] skill-logic expressions. Pure
/// Parse/Evaluate pins only; evaluator semantics (implicit join as AND,
/// %n as caller-supplied predicate) remain inferences, not native evidence.
/// </summary>
public sealed class OriginalSkillLogicRtF034PinsTests
{
    private const string MassDriver = "(2|8|15|16)!%1"; // ITM row 10
    private const string Disabler = "(6|11|2)&!%1"; // ITM row 156

    private static bool Eval(string logic, int[] skills, int[]? percent = null) =>
        OriginalSkillLogic.Parse(logic).Evaluate(skills.Contains, (percent ?? []).Contains);

    [Theory]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(15)]
    [InlineData(16)]
    public void MassDriverTrueForEachListedSkillWhenPercentRef1False(int skill)
    {
        Assert.True(Eval(MassDriver, [skill]));
        // percentRef(1) is the only index consulted: a true %2 does not block it.
        Assert.True(Eval(MassDriver, [skill], [2]));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(15)]
    [InlineData(16)]
    public void MassDriverFalseWhenPercentRef1TrueRegardlessOfSkill(int skill) =>
        Assert.False(Eval(MassDriver, [skill], [1]));

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(11)]
    public void MassDriverFalseWhenOnlyUnlistedSkillPresent(int skill) =>
        Assert.False(Eval(MassDriver, [skill]));

    [Fact]
    public void MassDriverFalseWithNoSkills()
    {
        Assert.False(Eval(MassDriver, []));
        Assert.False(Eval(MassDriver, [], [1]));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(11)]
    [InlineData(2)]
    public void DisablerTrueForEachListedSkillWhenPercentRef1False(int skill)
    {
        Assert.True(Eval(Disabler, [skill]));
        Assert.True(Eval(Disabler, [skill], [2]));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(11)]
    [InlineData(2)]
    public void DisablerFalseWhenPercentRef1TrueRegardlessOfSkill(int skill) =>
        Assert.False(Eval(Disabler, [skill], [1]));

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(8)]
    [InlineData(15)]
    [InlineData(16)]
    public void DisablerFalseWhenOnlyUnlistedSkillPresent(int skill) =>
        Assert.False(Eval(Disabler, [skill]));

    [Fact]
    public void DisablerFalseWithNoSkills()
    {
        Assert.False(Eval(Disabler, []));
        Assert.False(Eval(Disabler, [], [1]));
    }

    [Theory]
    [InlineData(MassDriver)]
    [InlineData(Disabler)]
    public void NamedExpressionsRoundTripExactly(string logic) =>
        Assert.Equal(logic, OriginalSkillLogic.Parse(logic).ToString());
}
