using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 鍵盤からはみ出すかどうかの判定と、音域の目印・聞き返しで色を付ける鍵盤を確かめる。
/// </summary>
public sealed class MelodyTests
{
    private const int KeyCount = 60;

    private static Melody CreateMelody(MelodyKind kind, int[] chord, params int[] notes)
    {
        return new Melody(
            "テスト",
            kind,
            new Chord(chord.Select(i => new Interval(i)).ToList(), 3),
            notes.Select(i => new Note(new Interval(i), 1)).ToList(),
            isProtected: false,
            isPremiumOnly: false);
    }

    private static Melody TwoOctaves => CreateMelody(MelodyKind.Standard, new[] { 0, 4, 7 }, 0, 12, 24, 12, 0);
    private static Melody DownOctave => CreateMelody(MelodyKind.Standard, new[] { -12, -8, -5 }, 0, -5, -8, -12);

    private static PianoNote Key(PianoNoteEnum note) => new(note);

    private static PianoKeyRange Range(PianoNoteEnum min, PianoNoteEnum max) => new(Key(min), Key(max));

    [TestCase(PianoNoteEnum.B4, true)]
    [TestCase(PianoNoteEnum.C5, false)]
    public void 一番高い音が鍵盤の上の端からはみ出すと弾けない(PianoNoteEnum root, bool expected)
    {
        Assert.AreEqual(expected, TwoOctaves.IsPlayableAt(Key(root), KeyCount));
    }

    [TestCase(PianoNoteEnum.C3, true)]
    [TestCase(PianoNoteEnum.B2, false)]
    public void 一番低い音が鍵盤の下の端からはみ出すと弾けない(PianoNoteEnum root, bool expected)
    {
        Assert.AreEqual(expected, DownOctave.IsPlayableAt(Key(root), KeyCount));
    }

    [Test]
    public void 音域の目印は最低音と最高音に付く()
    {
        Assert.AreEqual(Range(PianoNoteEnum.C4, PianoNoteEnum.C6), TwoOctaves.HighlightRangeAt(Key(PianoNoteEnum.C4)));
        Assert.AreEqual(Range(PianoNoteEnum.C3, PianoNoteEnum.C4), DownOctave.HighlightRangeAt(Key(PianoNoteEnum.C4)));
    }

    private static IEnumerable<MelodyKind> ChordOnlyKinds => new[] { MelodyKind.Chord, MelodyKind.ChordWithMetronome };

    [Test]
    public void 和音だけのメロディは上の目印が最低音の1オクターブ上に付く()
    {
        foreach (var kind in ChordOnlyKinds)
        {
            var melody = CreateMelody(kind, new[] { 0, 4, 7 });

            Assert.AreEqual(Range(PianoNoteEnum.C4, PianoNoteEnum.C5), melody.HighlightRangeAt(Key(PianoNoteEnum.C4)), kind.SavedName);
        }
    }

    [Test]
    public void 目印だけがはみ出すときは目印を出さないが弾ける()
    {
        var melody = CreateMelody(MelodyKind.Chord, new[] { 0, 4, 7 });
        var root = Key(PianoNoteEnum.C6);

        Assert.IsTrue(melody.IsPlayableAt(root, KeyCount));
        Assert.IsFalse(melody.CanHighlightAt(root, KeyCount));
        Assert.AreEqual(Range(PianoNoteEnum.C6, PianoNoteEnum.G6), melody.VisibleRangeAt(root, KeyCount));
    }

    [Test]
    public void 自動スクロールで見せる範囲は目印を含む()
    {
        var melody = CreateMelody(MelodyKind.Chord, new[] { 0, 4, 7 });

        Assert.AreEqual(Range(PianoNoteEnum.C4, PianoNoteEnum.C5), melody.VisibleRangeAt(Key(PianoNoteEnum.C4), KeyCount));
    }

    [Test]
    public void 聞き返しではメロディで使う鍵盤に重複なく色を付ける()
    {
        CollectionAssert.AreEqual(
            new[] { Key(PianoNoteEnum.C4), Key(PianoNoteEnum.C5), Key(PianoNoteEnum.C6) },
            TwoOctaves.GuideKeysAt(Key(PianoNoteEnum.C4)));
    }

    [Test]
    public void 音符のないメロディの聞き返しでは和音の鍵盤に色を付ける()
    {
        var melody = CreateMelody(MelodyKind.ChordWithMetronome, new[] { 0, 4, 7 });

        CollectionAssert.AreEqual(
            new[] { Key(PianoNoteEnum.C4), Key(PianoNoteEnum.E4), Key(PianoNoteEnum.G4) },
            melody.GuideKeysAt(Key(PianoNoteEnum.C4)));
    }

    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase(" 　", false)]
    [TestCase("a", true)]
    public void 空や空白だけの名前は使えない(string name, bool expected)
    {
        Assert.AreEqual(expected, Melody.IsValidName(name));
    }
}
