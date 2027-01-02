using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using NUnit.Framework;
using System;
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
    private const string SeedName = "savedata3";
    // 組み込みメロディ（シード）を加えずに読むための、存在しない名前。
    private const string MissingSeedName = "MelodyJsonLoaderTestsNoSeed";
    private const int BuiltInCount = 14;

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
        var melody = new Melody("ドレミ", MelodyKind.Standard, chord, notes, isProtected: false, isPremiumOnly: false);
        return new List<SavedMelody> { new(melody, 3) };
    }

    /// <summary>
    /// 本物の組み込みメロディを、テスト専用のファイル名で書き出して読む。
    /// </summary>
    private static List<SavedMelody> LoadBuiltIns()
    {
        File.WriteAllText(TestFilePath, Resources.Load<TextAsset>("savedata3").text);
        var builtIns = MelodyJsonLoader.LoadFromJsonResource(TestFileName, LegacyTestFileName, MissingSeedName);
        File.Delete(TestFilePath);
        return builtIns;
    }

    /// <summary>
    /// 旧アプリの保存データを書き出し、引き継いだメロディを返す。
    /// 組み込みメロディ（シード）は加えないので、旧データのメロディだけが返る。
    /// </summary>
    private static List<Melody> MigrateLegacy(params (string name, string notes, string beats)[] melodies)
    {
        var names = string.Join(",", melodies.Select(m => $"\"{m.name}\""));
        var tunes = string.Join(",", melodies.Select((m, i) => $"\"ScaleNote{i}\":[{m.notes}],\"ScaleBeat{i}\":[{m.beats}]"));
        File.WriteAllText(LegacyTestFilePath, $"{{\"ScaleNum\":{melodies.Length},\"ScaleName\":[{names}],{tunes}}}");
        LogAssert.Expect(LogType.Error, new Regex("シードJSONのロードに失敗"));

        return MelodyJsonLoader.LoadFromJsonResource(TestFileName, LegacyTestFileName, MissingSeedName)
            .Select(e => e.Melody)
            .ToList();
    }

    // 旧アプリの保存データのサンプル。手で確認するとき（テスト計画.md の 71〜77）と同じものを使う。
    private static string LegacySamplePath
        => Path.Combine(Application.dataPath, "..", "テストデータ", "savedata2.json");

    /// <summary>
    /// 旧アプリの保存データのサンプルを、本物の組み込みメロディと合わせて引き継ぐ。
    /// </summary>
    private static List<SavedMelody> MigrateSample()
    {
        File.Copy(LegacySamplePath, LegacyTestFilePath, overwrite: true);
        return LoadWithSeed();
    }

    private static List<SavedMelody> LoadWithSeed()
        => MelodyJsonLoader.LoadFromJsonResource(TestFileName, LegacyTestFileName, SeedName);

    private static bool CanSelect(Melody melody, Entitlement entitlement)
    {
        bool canSelect = false;
        melody.GateSelect(entitlement, onAllowed: () => canSelect = true, onDenied: () => canSelect = false);
        return canSelect;
    }

    // 名前・位置・音をまとめて比べるための文字列。
    private static string Describe(SavedMelody entry)
        => $"{entry.Position} {entry.Melody.Name} {DescribeNotes(entry.Melody)} 無料={CanSelect(entry.Melody, Entitlement.Free)}";

    private static string DescribeNotes(Melody melody)
        => string.Join(",", melody.Notes.Select(n => $"{n.Interval.Value}:{n.Beats}"));

    [TearDown]
    public void DeleteTestFiles()
    {
        File.Delete(TestFilePath);
        File.Delete(LegacyTestFilePath);
        if (Directory.Exists(TempFilePath))
        {
            Directory.Delete(TempFilePath);
        }
        foreach (var brokenPath in FindBrokenFiles())
        {
            File.Delete(brokenPath);
        }
    }

    // 壊れていて脇へよけたファイル。名前の後ろに日時が付く。
    private static string[] FindBrokenFiles()
        => Directory.GetFiles(Application.persistentDataPath, TestFileName + ".json.broken-*");

    [Test]
    public void 保存できたらtrueを返し読み直せる()
    {
        Assert.IsTrue(MelodyJsonLoader.TrySaveAllMelodies(TestFileName, CreateEntries()));

        var loaded = MelodyJsonLoader.LoadFromJsonResource(TestFileName, TestFileName, MissingSeedName);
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
        Assert.AreEqual(1, MelodyJsonLoader.LoadFromJsonResource(TestFileName, TestFileName, MissingSeedName).Count);
    }

    [Test]
    public void 保存データがなければ組み込みメロディで作って保存する()
    {
        var created = LoadWithSeed();

        Assert.AreEqual(BuiltInCount, created.Count);
        CollectionAssert.AreEqual(
            new[] { "Single", "Major Code", "Major& Metronome" },
            created.Where(e => e.Melody.IsProtected).Select(e => e.Melody.Name).ToArray(),
            "削除できないメロディ");
        Assert.IsTrue(File.Exists(TestFilePath));
    }

    [Test]
    public void 中身が壊れていたら別名で残して組み込みメロディで作り直す()
    {
        const string broken = "{壊れた";
        File.WriteAllText(TestFilePath, broken);
        LogAssert.Expect(LogType.Error, new Regex("JSONパースエラー"));
        LogAssert.Expect(LogType.Error, new Regex("保存データを読めないため作り直します"));

        Assert.AreEqual(BuiltInCount, LoadWithSeed().Count);
        Assert.AreEqual(broken, File.ReadAllText(FindBrokenFiles().Single()));
    }

    [Test]
    public void 読めないメロディが1つあっても残りを読む()
    {
        const string readable = "\"Chord\":{\"Intervals\":[0,4,7],\"Beats\":3},\"Notes\":[]";
        const string unreadable = "\"Chord\":{\"Intervals\":[0,4],\"Beats\":3},\"Notes\":[]";
        File.WriteAllText(
            TestFilePath,
            $"{{\"Melodies\":[{{\"Name\":\"a\",{readable}}},{{\"Name\":\"b\",{unreadable}}},{{\"Name\":\"\",{readable}}},{{\"Name\":\"c\",{readable}}}]}}");
        LogAssert.Expect(LogType.Error, new Regex("「b」を読み込めないためスキップ"));

        CollectionAssert.AreEqual(new[] { "a", "c" }, LoadWithSeed().Select(e => e.Melody.Name).ToArray());
    }

    [Test]
    public void ファイルを開けなければ空の一覧を返し元のファイルに触らない()
    {
        MelodyJsonLoader.TrySaveAllMelodies(TestFileName, CreateEntries());
        string before = File.ReadAllText(TestFilePath);
        LogAssert.Expect(LogType.Error, new Regex("メロディの読み込みエラー"));

        // ほかのソフトがつかんでいる状態を作る。
        using (new FileStream(TestFilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.IsEmpty(LoadWithSeed());
        }

        Assert.AreEqual(before, File.ReadAllText(TestFilePath));
        Assert.IsEmpty(FindBrokenFiles());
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

    [Test]
    public void 旧アプリの自作メロディは組み込みメロディの後ろに重複なく並ぶ()
    {
        var entries = MigrateSample();

        CollectionAssert.AreEqual(
            new[]
            {
                "Single", "Major Code", "Major& Metronome", "3tone", "1octave", "1.5octave", "Octave Repeat",
                "[↓]Octave", "[↓]Octave Repeat", "[~]Octave Repeat", "Broken Arpeggio", "Back&Forth", "2octave", "5tone",
                "3tone (2)", "レッスン", "レッスン (2)", "Melody",
                "自作 5", "自作 6", "自作 7", "自作 8", "自作 9", "自作 10",
                "自作 11", "自作 12", "自作 13", "自作 14", "自作 15"
            },
            entries.Select(e => e.Melody.Name).ToArray());
        CollectionAssert.AreEqual(
            Enumerable.Range(0, entries.Count).ToArray(),
            entries.Select(e => e.Position).ToArray());
    }

    [Test]
    public void 引き継いだ一覧は次の起動でも変わらない()
    {
        var migrated = MigrateSample();
        // 移行をやり直したのではなく、保存した一覧を読んだことを確かめるため、旧データを消しておく。
        File.Delete(LegacyTestFilePath);

        CollectionAssert.AreEqual(
            migrated.Select(Describe).ToArray(),
            LoadWithSeed().Select(Describe).ToArray());
    }

    [Test]
    public void 未購入では引き継いだ自作メロディだけ選べない()
    {
        var melodies = MigrateSample().Select(e => e.Melody).ToList();
        var premium = Entitlement.PremiumUntil(DateTimeOffset.UtcNow.AddDays(1));

        Assert.IsTrue(melodies.Take(BuiltInCount).All(m => CanSelect(m, Entitlement.Free)));
        Assert.IsFalse(melodies.Skip(BuiltInCount).Any(m => CanSelect(m, Entitlement.Free)));
        Assert.IsTrue(melodies.All(m => CanSelect(m, premium)));
    }

    [TestCase("3tone", "0:1,4:1,7:1,4:1,0:3")]
    [TestCase("3tone (2)", "0:1,4:1,9:1,4:1,0:3")]
    [TestCase("レッスン", "0:1,2:1,4:2")]
    [TestCase("レッスン (2)", "7:2,3:2,0:4")]
    [TestCase("Melody", "12:1,7:1,0:2")]
    public void 引き継いだメロディの音の高さと長さは変わらない(string name, string expectedNotes)
    {
        var melody = MigrateSample().Single(e => e.Melody.Name == name).Melody;

        Assert.AreEqual(expectedNotes, DescribeNotes(melody));
    }
}
