using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;

/// <summary>
/// 自動キー変更で、キーが何半音動くかを確かめる。
/// </summary>
public sealed class AutoKeyChangeStateTests
{
    [TestCase(AutoKeyChangeState.Up, 1)]
    [TestCase(AutoKeyChangeState.Down, -1)]
    public void 一周ごとに半音動く(AutoKeyChangeState state, int expected)
    {
        Assert.IsTrue(state.TryGetLoopStep(out var step));
        Assert.AreEqual(expected, step.Value);
    }

    [Test]
    public void オフなら次の周はない()
    {
        Assert.IsFalse(AutoKeyChangeState.None.TryGetLoopStep(out _));
    }

    [TestCase(AutoKeyChangeState.Down, AutoKeyChangeState.Up, 2)]
    [TestCase(AutoKeyChangeState.Up, AutoKeyChangeState.Down, -2)]
    public void 上下を切り替えると2半音動く(AutoKeyChangeState previous, AutoKeyChangeState current, int expected)
    {
        Assert.IsTrue(current.TryGetDirectionSwapStep(previous, out var step));
        Assert.AreEqual(expected, step.Value);
    }

    [TestCase(AutoKeyChangeState.None, AutoKeyChangeState.Up)]
    [TestCase(AutoKeyChangeState.None, AutoKeyChangeState.Down)]
    [TestCase(AutoKeyChangeState.Up, AutoKeyChangeState.None)]
    [TestCase(AutoKeyChangeState.Down, AutoKeyChangeState.None)]
    public void オンとオフの切り替えではすぐに動かない(AutoKeyChangeState previous, AutoKeyChangeState current)
    {
        Assert.IsFalse(current.TryGetDirectionSwapStep(previous, out _));
    }
}
