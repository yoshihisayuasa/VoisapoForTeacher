using Assets.Scripts.Domain.Modules;
using NUnit.Framework;

/// <summary>
/// 遅れて届いたホイールの入力だけを見分けることを確かめる。
/// </summary>
public sealed class StaleWheelRuleTests
{
    [TestCase(40.338, 40.338, Description = "同時")]
    [TestCase(40.338, 40.355, Description = "1フレーム差")]
    public void 続けて届いた入力と時刻が近ければ遅れていない(double wheelTime, double nextInputTime)
    {
        Assert.IsFalse(StaleWheelRule.IsStale(wheelTime, nextInputTime));
    }

    [TestCase(40.338, 44.019, Description = "実際に起きた値")]
    [TestCase(40.338, 40.5, Description = "回してすぐのクリック")]
    public void 続けて届いた入力よりずっと前なら遅れている(double wheelTime, double nextInputTime)
    {
        Assert.IsTrue(StaleWheelRule.IsStale(wheelTime, nextInputTime));
    }
}
