using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using NUnit.Framework;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// メロディの保存に成功したか失敗したかを、呼び出し側へ正しく返すことを確かめる。
/// 本物の保存データに触れないよう、テスト専用のファイル名を使う。
/// </summary>
public sealed class MelodyJsonLoaderTests
{
    private const string TestFileName = "MelodyJsonLoaderTests";

    private static string TestFilePath
        => Path.Combine(Application.persistentDataPath, TestFileName + ".json");

    // 本体と入れ替える前に、いったん書き出す一時ファイル。
    private static string TempFilePath => TestFilePath + ".tmp";

    private static List<SavedMelody> CreateEntries()
    {
        var chord = new Chord(new List<Interval> { new(0), new(4), new(7) }, 4);
        var notes = new List<Note> { new(new Interval(0), 1) };
        var melody = Melody.Create("ドレミ", MelodyKind.Standard, chord, notes, isProtected: false, isPremiumOnly: false);
        return new List<SavedMelody> { new(melody, 3) };
    }

    [TearDown]
    public void DeleteTestFiles()
    {
        File.Delete(TestFilePath);
        if (Directory.Exists(TempFilePath))
        {
            Directory.Delete(TempFilePath);
        }
    }

    [Test]
    public void 保存できたらtrueを返し読み直せる()
    {
        Assert.IsTrue(MelodyJsonLoader.TrySaveAllMelodies(TestFileName, CreateEntries()));

        var loaded = MelodyJsonLoader.LoadFromJsonResource(TestFileName, TestFileName);
        Assert.AreEqual(1, loaded.Count);
        Assert.AreEqual("ドレミ", loaded[0].Melody.Name);
        Assert.AreEqual(3, loaded[0].Position);
    }

    [Test]
    public void 保存できなければfalseを返し前回保存した内容を残す()
    {
        MelodyJsonLoader.TrySaveAllMelodies(TestFileName, CreateEntries());

        // 一時ファイルと同じ名前のフォルダを置き、書き込みを必ず失敗させる。
        Directory.CreateDirectory(TempFilePath);
        LogAssert.Expect(LogType.Error, new Regex("JSON保存エラー"));

        Assert.IsFalse(MelodyJsonLoader.TrySaveAllMelodies(TestFileName, new List<SavedMelody>()));
        Assert.AreEqual(1, MelodyJsonLoader.LoadFromJsonResource(TestFileName, TestFileName).Count);
    }
}
