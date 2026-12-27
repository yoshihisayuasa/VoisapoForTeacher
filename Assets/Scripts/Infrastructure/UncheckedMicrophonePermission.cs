namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// 許可を事前に確かめない環境用。Windows では、許可がなければマイクを開くときに失敗するので、そこで分かる。
    /// </summary>
    public sealed class UncheckedMicrophonePermission : IMicrophonePermission
    {
        public bool IsDenied => false;

        public bool IsUndetermined => false;
    }
}
