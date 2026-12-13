using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 先生→生徒へメロディを送るときの JSON 変換を確かめる。
/// MelodyData は internal でテストから使えないため、受信側の入力は JSON の文字列で直接書く。
/// 予期しない Debug.LogError はテストの失敗になるので、エラーログが出るケースは LogAssert.Expect で先に宣言する。
/// </summary>
public sealed class MelodyNetworkSerializerTests
{
    private static Melody CreateMelody()
    {
        var chord = new Chord(new List<Interval> { new(0), new(4), new(7) }, 4);
        var notes = new List<Note> { new(new Interval(0), 1), new(new Interval(2), 2) };
        return Melody.Create("ドレミ", MelodyKind.Single, chord, notes, isProtected: true, isPremiumOnly: true);
    }

    [Test]
    public void 送ったメロディをそのまま復元できる()
    {
        var json = MelodyNetworkSerializer.Serialize(CreateMelody());

        Assert.IsTrue(MelodyNetworkSerializer.TryDeserialize(json, out var melody));
        Assert.AreEqual("ドレミ", melody.Name);
        Assert.AreSame(MelodyKind.Single, melody.Kind);
        Assert.IsTrue(melody.IsProtected);
        Assert.IsTrue(melody.IsPremiumOnly);
        Assert.AreEqual(4, melody.Chord.Beats);
        CollectionAssert.AreEqual(new[] { 0, 4, 7 }, melody.Chord.Intervals.Select(i => i.Value).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 2 }, melody.Notes.Select(n => n.Interval.Value).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2 }, melody.Notes.Select(n => n.Beats).ToArray());
    }

    [TestCase(null)]
    [TestCase("")]
    public void 空の文字列は読めない(string json)
    {
        Assert.IsFalse(MelodyNetworkSerializer.TryDeserialize(json, out var melody));
        Assert.IsNull(melody);
    }

    [Test]
    public void 名前が空のメロディは読めない()
    {
        var json = "{\"Name\":\"\",\"Chord\":{\"Intervals\":[0,4,7],\"Beats\":4},\"Notes\":[]}";

        Assert.IsFalse(MelodyNetworkSerializer.TryDeserialize(json, out var melody));
        Assert.IsNull(melody);
    }

    [Test]
    public void 壊れたJSONは読めずエラーを記録する()
    {
        LogAssert.Expect(LogType.Error, new Regex("メロディの復元に失敗"));

        Assert.IsFalse(MelodyNetworkSerializer.TryDeserialize("{壊れた", out var melody));
        Assert.IsNull(melody);
    }

    [Test]
    public void 和音が3音でなければ読めずエラーを記録する()
    {
        LogAssert.Expect(LogType.Error, new Regex("メロディの復元に失敗"));
        var json = "{\"Name\":\"a\",\"Chord\":{\"Intervals\":[0,4],\"Beats\":4},\"Notes\":[]}";

        Assert.IsFalse(MelodyNetworkSerializer.TryDeserialize(json, out var melody));
        Assert.IsNull(melody);
    }

    [Test]
    public void 知らない種別名はStandardとして読む()
    {
        // 新しい版の先生アプリが、古い生徒アプリの知らない種別を送ってきた場合。
        var json = "{\"Name\":\"a\",\"Kind\":\"FutureKind\",\"Chord\":{\"Intervals\":[0,4,7],\"Beats\":4},\"Notes\":[]}";

        Assert.IsTrue(MelodyNetworkSerializer.TryDeserialize(json, out var melody));
        Assert.AreSame(MelodyKind.Standard, melody.Kind);
    }
}
