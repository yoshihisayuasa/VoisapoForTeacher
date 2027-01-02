namespace Assets.Scripts.Infrastructure
{
    /// <summary>マイクの一覧を合わせるオブジェクトの生成箇所。プラットフォーム分岐の #if はここに閉じる。</summary>
    public static class MicrophoneListFactory
    {
        public static IMicrophoneList Create()
        {
#if ENABLE_WINMD_SUPPORT
            return UwpMicrophoneList.Instance;
#else
            return new LiveMicrophoneList();
#endif
        }
    }
}
