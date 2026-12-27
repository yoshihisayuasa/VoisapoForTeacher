namespace Assets.Scripts.Infrastructure
{
    /// <summary>マイクの許可を調べるオブジェクトの生成箇所。プラットフォーム分岐の #if はここに閉じる。</summary>
    public static class MicrophonePermissionFactory
    {
        public static IMicrophonePermission Create()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return new MacMicrophonePermission();
#else
            return new UncheckedMicrophonePermission();
#endif
        }
    }
}
