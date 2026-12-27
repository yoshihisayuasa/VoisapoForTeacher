namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// マイクの使用を OS に許可されているか。
    /// 拒否されていてもマイクを開けてしまい、無音が録れる OS（macOS）があるため、開く前に確かめる。
    /// </summary>
    public interface IMicrophonePermission
    {
        /// <summary>使用を拒否されているか（管理者などに制限されているときも含む）。</summary>
        bool IsDenied { get; }

        /// <summary>まだユーザーが答えていないか。マイクを開くと OS が許可を尋ねる。</summary>
        bool IsUndetermined { get; }
    }
}
