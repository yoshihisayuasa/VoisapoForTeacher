using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using NUnit.Framework;
using System.Linq;

/// <summary>
/// Resources のテンプレート JSON（MelodyCreateTemplate.json）を本物のまま読ませて確かめる。
/// テンプレートを足したり並べ替えたりしたら、名前の並びもここで直す。
/// </summary>
public sealed class MelodyTemplateLoaderTests
{
    [Test]
    public void テンプレートを11件JSONに書いた順で読む()
    {
        var templates = MelodyTemplateLoader.LoadTemplates();

        CollectionAssert.AreEqual(
            new[]
            {
                "3tone", "1octave", "1.5octave", "Octave Repeat", "[↓]Octave",
                "[↓]Octave Repeat", "[~]Octave Repeat", "Broken Arpeggio",
                "Back&Forth", "2octave", "5tone",
            },
            templates.Select(t => t.Name).ToArray());
    }

    [Test]
    public void どのテンプレートも和音が3音で音が1つ以上ある()
    {
        foreach (var template in MelodyTemplateLoader.LoadTemplates())
        {
            Assert.AreEqual(Chord.Length, template.Chord.Intervals.Count, template.Name);
            Assert.Greater(template.Chord.Beats, 0, template.Name);
            Assert.IsNotEmpty(template.Notes, template.Name);
            Assert.IsTrue(template.Notes.All(n => n.Beats > 0), template.Name);
        }
    }

    [Test]
    public void テンプレートは標準の種別で保護も課金制限もない()
    {
        foreach (var template in MelodyTemplateLoader.LoadTemplates())
        {
            Assert.AreSame(MelodyKind.Standard, template.Kind, template.Name);
            Assert.IsFalse(template.IsProtected, template.Name);
            Assert.IsFalse(template.IsPremiumOnly, template.Name);
        }
    }
}
