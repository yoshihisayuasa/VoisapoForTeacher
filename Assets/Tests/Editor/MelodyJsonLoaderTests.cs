using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using NUnit.Framework;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// メロディの保存に成功したか失敗したかを、呼び出し側へ正しく返すことと、
/// 旧アプリの保存データから自作メロディを失わずに引き継ぐことを確かめる。
/// 本物の保存データに触れないよう、テスト専用のファイル名を使う。
/// </summary>
public sealed class MelodyJsonLoaderTests
{
    private const string TestFileName = "MelodyJsonLoaderTests";
    private const string LegacyTestFileName = "MelodyJsonLoaderTestsLegacy";

    // 旧アプリの組み込みメロディ。先頭の3音は和音。最後の音が、今の組み込みメロディより短い版。
    private static readonly (string name, string notes, string beats)[] LegacyBuiltIns =
    {
        ("*Single", "0,0,0,0", "0,0,0,1"),
        ("*Major Code", "0,4,7", "3,3,3"),
        ("3tone", "0,4,7,0,4,7,4,0", "3,3,3,1,1,1,1,2"),
        ("1octave", "0,4,7,0,4,7,12,7,4,0", "3,3,3,1,1,1,1,1,1,2"),
        ("1.5octave", "0,4,7,0,4,7,12,16,19,17,14,11,7,5,2,0", "3,3,3,1,1,1,1,1,1,1,1,1,1,1,1,2"),
        ("Octave Repeat", "0,4,7,0,4,7,12,12,12,12,7,4,0", "3,3,3,1,1,1,1,1,1,1,1,1,2"),
        ("[↓]Octave", "-12,-8,-5,0,-5,-8,-12", "3,3,3,1,1,1,2"),
        ("[↓]Octave Rpeat", "-12,-8,-5,0,0,0,0,-5,-8,-12", "3,3,3,1,1,1,1,1,1,2"),
        ("[～]Octave Repeat", "0,4,7,0,4,7,12,12,12,12,7,4,0", "3,3,3,1,1,1,1,1,1,3,1,1,2"),
        ("Broken Arpeggio", "0,4,7,0,7,4,12,7,4,0,7,4,12,7,4,0", "3,3,3,1,1,1,1,1,1,1,1,1,1,1,1,2"),
        ("Back&Forth", "-12,-8,-5,0,-5,-8,-12,-8,-5,0,-5,-8,-12", "3,3,3,1,1,1,1,1,1,1,1,1,2"),
        ("2octave", "0,4,7,0,4,7,12,16,19,24,19,16,12,7,4,0", "3,3,3,1,1,1,1,1,1,1,1,1,1,1,1,2"),
        (" 5tone", "0,4,7,0,2,4,5,7,5,4,2,0", "3,3,3,1,1,1,1,1,1,1,1,2"),
    };

    private static string TestFilePath
        => Path.Combine(Application.persistentDataPath, TestFileName + ".json");

    private static string LegacyTestFilePath
        => Path.Combine(Application.persistentDataPath, LegacyTestFileName + ".json");

    // 本体と入れ替える前に、いったん書き出す一時ファイル。
    private static string TempFilePath => TestFilePath + ".tmp";

    private static List<SavedMelody> CreateEntries()
    {
        var chord = new Chord(new List<Interval> { new(0), new(4), new(7) }, 4);
        var notes = new List<Note> { new(new Interval(0), 1) };
        var melody = Melody.Create("ドレミ", MelodyKind.Standard, chord, notes, isProtected: false, isPremiumOnly: false);
        return new List<SavedMelody> { new(melody, 3) };
    }

    /// <summary>
    /// 本物の組み込みメロディを、テスト専用のファイル名で書き出して読む。
    /// </summary>
    private static List<SavedMelody> LoadBuiltIns()
    {
        File.WriteAllText(TestFilePath, Resources.Load<TextAsset>("savedata3").text);
        var builtIns = MelodyJsonLoader.LoadFromJsonResource(TestFileName, LegacyTestFileName);
        File.Delete(TestFilePath);
        return builtIns;
    }

    /// <summary>
    /// 旧アプリの保存データを書き出し、引き継いだメロディを返す。
    /// テスト専用のファイル名では組み込みメロディ（シード）が見つからないので、旧データのメロディだけが返る。
    /// </summary>
    private static List<Melody> MigrateLegacy(params (string name, string notes, string beats)[] melodies)
    {
        var names = string.Join(",", melodies.Select(m => $"\"{m.name}\""));
        var tunes = string.Join(",", melodies.Select((m, i) => $"\"ScaleNote{i}\":[{m.notes}],\"ScaleBeat{i}\":[{m.beats}]"));
        File.WriteAllText(LegacyTestFilePath, $"{{\"ScaleNum\":{melodies.Length},\"ScaleName\":[{names}],{tunes}}}");
        LogAssert.Expect(LogType.Error, new Regex("シードJSONのロードに失敗"));

        return MelodyJsonLoader.LoadFromJsonResource(TestFileName, LegacyTestFileName)
            .Select(e => e.Melody)
            .ToList();
    }

    [TearDown]
    public void DeleteTestFiles()
    {
        File.Delete(TestFilePath);
        File.Delete(LegacyTestFilePath);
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

    [Test]
    public void 旧アプリの自作メロディは名前が同じでも空でも引き継ぐ()
    {
        var melodies = MigrateLegacy(
            ("レッスン", "0,4,7,0", "3,3,3,1"),
            ("レッスン", "0,4,7,2", "3,3,3,1"),
            ("レッスン", "0,4,7,4", "3,3,3,1"),
            ("", "0,4,7,5", "3,3,3,1"));

        CollectionAssert.AreEqual(
            new[] { "レッスン", "レッスン (2)", "レッスン (3)", "Melody" },
            melodies.Select(m => m.Name).ToArray());
        CollectionAssert.AreEqual(
            new[] { 0, 2, 4, 5 },
            melodies.Select(m => m.Notes.Single().Interval.Value).ToArray());
    }

    [Test]
    public void 旧アプリの組み込みメロディは今の組み込みメロディの写しとみなす()
    {
        var builtIns = LoadBuiltIns();
        var melodies = MigrateLegacy(LegacyBuiltIns);

        Assert.AreEqual(LegacyBuiltIns.Length, melodies.Count);
        foreach (var melody in melodies)
        {
            Assert.IsTrue(builtIns.Exists(e => melody.IsCopyOf(e.Melody)), melody.Name);
        }
    }

    [TestCase("0,3,7,0,4,7,4,0", "3,3,3,1,1,1,1,3", Description = "和音が違う")]
    [TestCase("0,4,7,0,4,9,4,0", "3,3,3,1,1,1,1,3", Description = "音の高さが違う")]
    [TestCase("0,4,7,0,4,7,4,0", "3,3,3,2,2,2,2,3", Description = "音の長さが違う")]
    public void 組み込みメロディと同じ名前でも中身が違えば写しとみなさない(string notes, string beats)
    {
        var builtIns = LoadBuiltIns();
        var melody = MigrateLegacy(("3tone", notes, beats)).Single();

        Assert.IsFalse(builtIns.Exists(e => melody.IsCopyOf(e.Melody)));
    }
}
