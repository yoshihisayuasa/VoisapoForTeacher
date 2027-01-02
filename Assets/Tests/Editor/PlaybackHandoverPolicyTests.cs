using Assets.Scripts.Domain.Modules;
using NUnit.Framework;

/// <summary>
/// 音を鳴らす側が前の演奏と変わったときだけ、前の演奏の終わりから 0.3 秒空けることを確かめる。
/// </summary>
public sealed class PlaybackHandoverPolicyTests
{
    private const float Tolerance = 0.0001f;

    /// <summary>10 秒の時点で、自分の側で鳴らした演奏が終わった状態を作る。</summary>
    private static PlaybackHandoverPolicy CreateAfterOwnSession()
    {
        var policy = new PlaybackHandoverPolicy();
        policy.BeginSession(isSoundSide: true, now: 5f);
        policy.EndSession(now: 10f);
        return policy;
    }

    [TestCase(true)]
    [TestCase(false)]
    public void 最初の演奏は待たない(bool isSoundSide)
    {
        Assert.AreEqual(0f, new PlaybackHandoverPolicy().BeginSession(isSoundSide, now: 0f));
    }

    [Test]
    public void 鳴らす側が同じなら待たない()
    {
        Assert.AreEqual(0f, CreateAfterOwnSession().BeginSession(isSoundSide: true, now: 10f));
    }

    [TestCase(10f, 0.3f, Description = "終わってすぐ")]
    [TestCase(10.1f, 0.2f, Description = "0.1秒たっている")]
    [TestCase(11f, 0f, Description = "もう0.3秒を過ぎている")]
    public void 鳴らす側が変わると終わりから300ミリ秒になるまで待つ(float now, float expected)
    {
        Assert.AreEqual(expected, CreateAfterOwnSession().BeginSession(isSoundSide: false, now), Tolerance);
    }

    [Test]
    public void 鳴り終わったあとに停止しても待ち時間は延びない()
    {
        var policy = CreateAfterOwnSession();
        policy.EndSession(now: 20f);

        Assert.AreEqual(0f, policy.BeginSession(isSoundSide: false, now: 20f));
    }
}
