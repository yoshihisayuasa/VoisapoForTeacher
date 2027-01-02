using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// メロディ作成画面での入力・取り消し・マス数の上限と、保存するメロディへの変換を確かめる。
/// </summary>
public sealed class MelodyDraftTests
{
    private static MelodyDraft CreateDraft(params PianoNoteEnum[] keys)
    {
        var draft = new MelodyDraft();
        foreach (var key in keys)
        {
            draft.AddNote(new PianoNote(key));
        }
        return draft;
    }

    /// <summary>和音の3音だけが入った下書き。</summary>
    private static MelodyDraft CreateChordOnly()
        => CreateDraft(PianoNoteEnum.C4, PianoNoteEnum.E4, PianoNoteEnum.G4);

    private static string DescribeChord(MelodyDraft draft)
        => string.Join(",", draft.ChordNotes.Select(n => n?.DisplayText ?? "-"));

    private static string DescribeMelody(MelodyDraft draft)
        => string.Join(",", draft.MelodyNotes.Select(n => $"{n.DisplayText}:{n.Beats}"));

    [Test]
    public void はじめの3音が和音になり押した順に関係なく高い順に並ぶ()
    {
        var draft = CreateDraft(PianoNoteEnum.E4, PianoNoteEnum.C4, PianoNoteEnum.G4, PianoNoteEnum.D4);

        Assert.AreEqual("G4,E4,C4", DescribeChord(draft));
        Assert.AreEqual("D4:1", DescribeMelody(draft));
    }

    [Test]
    public void 和音3音とメロディ1音がそろうと再生と保存ができる()
    {
        var draft = CreateDraft(PianoNoteEnum.C4, PianoNoteEnum.E4);
        Assert.IsFalse(draft.CanPreview);

        draft.AddNote(new PianoNote(PianoNoteEnum.G4));
        Assert.IsFalse(draft.CanPreview);

        draft.AddNote(new PianoNote(PianoNoteEnum.C4));
        Assert.IsTrue(draft.CanPreview);
    }

    [Test]
    public void 和音がそろうまでは伸ばせない()
    {
        var draft = CreateDraft(PianoNoteEnum.C4, PianoNoteEnum.E4);
        draft.Extend();

        Assert.IsFalse(draft.CanExtend);
        Assert.AreEqual(1, draft.ChordBeats);
    }

    [Test]
    public void メロディがなければ和音をあれば最後の音を伸ばす()
    {
        var draft = CreateChordOnly();
        draft.Extend();
        draft.AddNote(new PianoNote(PianoNoteEnum.C4));
        draft.AddNote(new PianoNote(PianoNoteEnum.D4));
        draft.Extend();

        Assert.AreEqual(2, draft.ChordBeats);
        Assert.AreEqual("C4:1,D4:2", DescribeMelody(draft));
    }

    [Test]
    public void 削除すると最後の操作から順に取り消す()
    {
        var draft = CreateDraft(PianoNoteEnum.E4, PianoNoteEnum.G4, PianoNoteEnum.C4);
        draft.Extend();
        draft.AddNote(new PianoNote(PianoNoteEnum.D4));
        draft.Extend();

        var history = new List<string>();
        while (draft.HasAnyInput)
        {
            draft.DeleteLast();
            history.Add($"{DescribeChord(draft)} {draft.ChordBeats} [{DescribeMelody(draft)}]");
        }

        CollectionAssert.AreEqual(
            new[]
            {
                "G4,E4,C4 2 [D4:1]",
                "G4,E4,C4 2 []",
                "G4,E4,C4 1 []",
                "G4,E4,- 1 []",
                "E4,-,- 1 []",
                "-,-,- 1 []",
            },
            history);
    }

    [Test]
    public void マスが26個埋まると足すことも伸ばすこともできない()
    {
        var draft = CreateChordOnly();
        // 和音を伸ばした分で 1 マス、音で 25 マス使う。
        draft.Extend();
        for (int i = 0; i < 25; i++)
        {
            Assert.IsTrue(draft.CanExtend, $"{i} 音目の前");
            draft.AddNote(new PianoNote(PianoNoteEnum.C4));
        }

        Assert.IsFalse(draft.CanExtend);
        draft.AddNote(new PianoNote(PianoNoteEnum.D4));
        draft.Extend();

        Assert.AreEqual(25, draft.MelodyNotes.Count);
        Assert.AreEqual(25, draft.MelodyNotes.Sum(n => n.Beats));
    }

    [Test]
    public void 全削除するとすべて消える()
    {
        var draft = CreateChordOnly();
        draft.Extend();
        draft.AddNote(new PianoNote(PianoNoteEnum.C4));
        draft.ClearAll();

        Assert.IsFalse(draft.HasAnyInput);
        Assert.AreEqual("-,-,-", DescribeChord(draft));
        Assert.AreEqual(1, draft.ChordBeats);
        Assert.IsEmpty(draft.MelodyNotes);
    }

    [Test]
    public void メロディの1音目を根音にした自作メロディになる()
    {
        var draft = CreateDraft(
            PianoNoteEnum.C4, PianoNoteEnum.E4, PianoNoteEnum.G4,
            PianoNoteEnum.E4, PianoNoteEnum.G4, PianoNoteEnum.C4);
        draft.Extend();

        var melody = draft.Build("自作");

        Assert.AreEqual(new PianoNote(PianoNoteEnum.E4), draft.Root);
        Assert.AreEqual("自作", melody.Name);
        Assert.AreSame(MelodyKind.Standard, melody.Kind);
        CollectionAssert.AreEqual(new[] { -4, 0, 3 }, melody.Chord.Intervals.Select(i => i.Value).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 3, -4 }, melody.Notes.Select(n => n.Interval.Value).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 1, 2 }, melody.Notes.Select(n => n.Beats).ToArray());
        Assert.IsFalse(melody.IsProtected, "削除できる");
        Assert.IsTrue(melody.IsPremiumOnly, "選ぶのに購読が必要");
    }

    [Test]
    public void テンプレートを選ぶと前の内容を消して置き換える()
    {
        var draft = CreateDraft(
            PianoNoteEnum.D5, PianoNoteEnum.E5, PianoNoteEnum.F5, PianoNoteEnum.G5, PianoNoteEnum.A5, PianoNoteEnum.B5);
        var template = new Melody(
            "テンプレート",
            MelodyKind.Standard,
            new Chord(new List<Interval> { new(0), new(4), new(7) }, 3),
            new List<Note> { new(new Interval(0), 1), new(new Interval(12), 2) },
            isProtected: false,
            isPremiumOnly: false);

        draft.LoadFrom(template, PianoNote.DefaultRoot);

        Assert.AreEqual("G4,E4,C4", DescribeChord(draft));
        Assert.AreEqual(3, draft.ChordBeats);
        Assert.AreEqual("C4:1,C5:2", DescribeMelody(draft));
    }
}
