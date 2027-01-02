using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;

/// <summary>
/// 鍵盤の端での根音の動きと、拡大率・音量の範囲を確かめる。
/// </summary>
public sealed class KeyboardRulesTests
{
    private const int KeyCount = 60;

    [Test]
    public void 鍵盤はC2からB6までの60鍵()
    {
        Assert.AreEqual(0, new PianoNote(PianoNoteEnum.C2).Index);
        Assert.AreEqual(KeyCount - 1, new PianoNote(PianoNoteEnum.B6).Index);
    }

    [TestCase(PianoNoteEnum.C4, 1, PianoNoteEnum.C4Sharp)]
    [TestCase(PianoNoteEnum.C4, -6, PianoNoteEnum.F3Sharp)]
    [TestCase(PianoNoteEnum.D2, -6, PianoNoteEnum.C2, Description = "下の端で止まる")]
    [TestCase(PianoNoteEnum.A6, 6, PianoNoteEnum.B6, Description = "上の端で止まる")]
    public void 根音は鍵盤の端より先には動かない(PianoNoteEnum from, int delta, PianoNoteEnum expected)
    {
        Assert.AreEqual(new PianoNote(expected), new PianoNote(from).MovedBy(delta, KeyCount));
    }

    [TestCase(0.1f, 0.5f)]
    [TestCase(1.3f, 1.3f)]
    [TestCase(5f, 2f)]
    public void 拡大率は半分から2倍まで(float value, float expected)
    {
        Assert.AreEqual(expected, new PianoScale(value).Value);
    }

    [Test]
    public void ホイールで拡大縮小しても範囲を出ない()
    {
        var scale = new PianoScale(PianoScale.Default);

        Assert.Greater(scale.Zoom(0.1f).Value, scale.Value);
        Assert.Less(scale.Zoom(-0.1f).Value, scale.Value);
        Assert.AreEqual(2f, scale.Zoom(10f).Value);
        Assert.AreEqual(0.5f, scale.Zoom(-10f).Value);
    }

    [TestCase(-1f, 0f)]
    [TestCase(0.4f, 0.4f)]
    [TestCase(2f, 1f)]
    public void 音量は0から1まで(float value, float expected)
    {
        Assert.AreEqual(expected, new Volume(value).Value);
    }
}
