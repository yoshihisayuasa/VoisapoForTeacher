using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;
using System;

/// <summary>
/// BPM の刻みと下限、BPM から決まる時間を確かめる。
/// </summary>
public sealed class BPMTests
{
    [Test]
    public void 一度に10ずつ変わる()
    {
        Assert.AreEqual(130, new BPM(120).Increment().Value);
        Assert.AreEqual(110, new BPM(120).Decrement().Value);
    }

    [TestCase(10)]
    [TestCase(15)]
    public void 下げても10より小さくならない(int value)
    {
        Assert.AreEqual(10, new BPM(value).Decrement().Value);
    }

    [Test]
    public void 上限はない()
    {
        Assert.AreEqual(1010, new BPM(1000).Increment().Value);
    }

    [Test]
    public void 下限より小さい値では作れない()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BPM(9));
    }

    [Test]
    public void 音は1拍の6割の長さをかけて小さくする()
    {
        var bpm = new BPM(120);

        Assert.AreEqual(0.5f, bpm.SecondPerBeat, 0.0001f);
        Assert.AreEqual(0.3f, bpm.KeyFadeOutSeconds, 0.0001f);
    }
}
