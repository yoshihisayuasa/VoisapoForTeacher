using Assets.Scripts.Domain.Modules;
using NUnit.Framework;

/// <summary>
/// 入力の時刻が壊れているときだけ、直前の入力と同じ時刻に直すことを確かめる。
/// </summary>
public sealed class InputTimestampRuleTests
{
    private const double Now = 100;
    private const double Previous = 90;

    [TestCase(100, Description = "現在と同じ")]
    [TestCase(106.3, Description = "マウスの時刻が数秒進んでいる")]
    [TestCase(80, Description = "直前の入力より古い")]
    [TestCase(0, Description = "起動した時点")]
    public void 正常な時刻は変えない(double eventTime)
    {
        Assert.AreEqual(eventTime, InputTimestampRule.Correct(eventTime, Now, Previous));
    }

    [TestCase(1.6937568914092829e+190, Description = "実際に起きた値")]
    [TestCase(Now + 24 * 60 * 60, Description = "ちょうど1日先")]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NaN)]
    public void 壊れた時刻は直前の入力と同じ時刻に直す(double eventTime)
    {
        Assert.AreEqual(Previous, InputTimestampRule.Correct(eventTime, Now, Previous));
    }
}
