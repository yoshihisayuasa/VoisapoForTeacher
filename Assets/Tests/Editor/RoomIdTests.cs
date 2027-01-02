using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;

/// <summary>
/// ルームIDが4桁の数字に限られることを確かめる。
/// </summary>
public sealed class RoomIdTests
{
    [Test]
    public void 発行するIDはいつも4桁の数字()
    {
        // 乱数なので、0 で始まる番号（1割）が必ず混ざる回数だけ試す。
        for (int i = 0; i < 1000; i++)
        {
            StringAssert.IsMatch("^[0-9]{4}$", RoomId.Generate().ToString());
        }
    }

    [TestCase("0000")]
    [TestCase("0123")]
    [TestCase("9999")]
    public void 数字4桁なら先頭の0も残して読める(string text)
    {
        Assert.IsTrue(RoomId.TryParse(text, out var roomId));
        Assert.AreEqual(text, roomId.ToString());
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("123")]
    [TestCase("12345")]
    [TestCase("12a4")]
    [TestCase("-123")]
    [TestCase(" 123")]
    public void 数字4桁でなければ読めない(string text)
    {
        Assert.IsFalse(RoomId.TryParse(text, out var roomId));
        Assert.IsNull(roomId);
    }
}
