namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// Unity が持つマイクの一覧（Microphone.devices）を、今つながっているマイクに合わせる。
    /// 抜き差ししても一覧が古いままの環境（Windows）があるため、マイクを開く前や一覧を見せる前に合わせる。
    /// </summary>
    public interface IMicrophoneList
    {
        /// <summary>まだ一覧に出ていない抜き差しがあるか。</summary>
        bool HasMissedChange { get; }

        /// <summary>抜かれたのに、まだ一覧に残っているマイクがあるか。</summary>
        bool HasMissedUnplug { get; }

        /// <summary>
        /// まだ一覧に出ていない抜き差しがあれば、一覧を合わせて true を返す。なければ何もしない。
        /// true のときは、鳴っている音が止まり、開いていたマイクも使えなくなっている。
        /// </summary>
        bool Refresh();
    }
}
