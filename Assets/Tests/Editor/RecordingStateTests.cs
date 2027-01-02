using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;

/// <summary>
/// 録音ボタンの有効・無効が、マイクを開けたかどうかで正しく変わることを確かめる。
/// </summary>
public sealed class RecordingStateTests
{
    [Test]
    public void マイクを開ければ有効になる()
    {
        Assert.AreSame(RecordingState.Enabled, RecordingState.Disabled.Toggle(() => true, Assert.Fail));
    }

    [Test]
    public void マイクを開けなければ無効のまま()
    {
        Assert.AreSame(RecordingState.Disabled, RecordingState.Disabled.Toggle(() => false, Assert.Fail));
    }

    [Test]
    public void 有効のときに押すとマイクを閉じて無効になる()
    {
        bool isClosed = false;

        var next = RecordingState.Enabled.Toggle(FailToOpen, () => isClosed = true);

        Assert.AreSame(RecordingState.Disabled, next);
        Assert.IsTrue(isClosed);
    }

    [Test]
    public void 有効のときにマイクを選び直すと開けたかどうかで決まる()
    {
        Assert.AreSame(RecordingState.Enabled, RecordingState.Enabled.ChangeMic(() => true));
        Assert.AreSame(RecordingState.Disabled, RecordingState.Enabled.ChangeMic(() => false));
    }

    [Test]
    public void 無効のときはマイクを選び直しても開かない()
    {
        Assert.AreSame(RecordingState.Disabled, RecordingState.Disabled.ChangeMic(FailToOpen));
    }

    [Test]
    public void 有効でマイクを使えるときだけフレーズを録り始める()
    {
        bool hasBegun = false;

        Assert.AreSame(RecordingState.Enabled, RecordingState.Enabled.BeginPhrase(() => true, () => hasBegun = true));
        Assert.IsTrue(hasBegun);
    }

    [Test]
    public void マイクを使えなくなっていたら録らずに無効へ戻る()
    {
        Assert.AreSame(RecordingState.Disabled, RecordingState.Enabled.BeginPhrase(() => false, Assert.Fail));
    }

    [Test]
    public void 無効のときはフレーズを録らない()
    {
        Assert.AreSame(RecordingState.Disabled, RecordingState.Disabled.BeginPhrase(FailToOpen, Assert.Fail));
    }

    private static bool FailToOpen()
    {
        Assert.Fail("マイクを開いてはいけない");
        return false;
    }
}
