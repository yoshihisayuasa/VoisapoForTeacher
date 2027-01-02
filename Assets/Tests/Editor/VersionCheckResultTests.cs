using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.StaticValues;
using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;

/// <summary>
/// 更新の案内を出すかどうかと、相手のアプリが古いかどうかの判定を確かめる。
/// </summary>
public sealed class VersionCheckResultTests
{
    private static string FindUpdate(string store, string current)
    {
        string found = null;
        VersionCheckResult.Compare(new AppVersion(store), new AppVersion(current), "url")
            .IfUpdateAvailable((latest, url) => found = $"{latest} {url}");
        return found;
    }

    [TestCase("2.0.1", "2.0.0")]
    [TestCase("2.1.0", "2.0.9")]
    [TestCase("3.0.0", "2.9.9")]
    [TestCase("2.0.10", "2.0.9", Description = "文字ではなく数字として比べる")]
    public void ストアのほうが新しければ番号とURLを知らせる(string store, string current)
    {
        Assert.AreEqual($"{store} url", FindUpdate(store, current));
    }

    [TestCase("2.0.0", "2.0.0")]
    [TestCase("2.0.0", "2.0.1")]
    public void 同じか自分のほうが新しければ知らせない(string store, string current)
    {
        Assert.IsNull(FindUpdate(store, current));
    }

    [Test]
    public void 数字2つの番号は3つの番号より古いとみなす()
    {
        // 仕様書で「必ず3つの数字で書く」と決めている理由。
        Assert.IsTrue(new AppVersion("2.0.0").IsNewerThan(new AppVersion("2.0")));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("abc")]
    public void 番号でない文字列は読めない(string text)
    {
        Assert.IsFalse(AppVersion.TryCreate(text, out _));
    }

    [TestCase("1.9.9", true)]
    [TestCase("2.0.0", false)]
    [TestCase("2.0.1", false)]
    public void 相手のアプリは2_0_0より前なら古い(string peer, bool expected)
    {
        Assert.AreEqual(expected, LessonRules.MinimumPeerVersion.IsNewerThan(new AppVersion(peer)));
    }
}
