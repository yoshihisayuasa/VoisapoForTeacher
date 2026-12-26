using System;

namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// Record &amp; Play の録音を有効にしているか。状態ごとの遷移と可否は状態自身が持ち、
    /// 呼び出し側は状態を読んで分岐せず、起きた出来事を伝えて次の状態を受け取る。
    /// インスタンスはここに並ぶ2つだけで、外からは作れない。
    ///
    /// 遷移:
    /// ・Disabled --クリック（マイクを開けたとき）--> Enabled。開けなければ Disabled のまま
    /// ・Enabled --クリック--> Disabled
    /// ・Enabled --マイクの選び直し--> 新しいマイクを開けたら Enabled のまま、開けなければ Disabled
    /// ・Disabled --マイクの選び直し--> Disabled のまま（マイクは開かない）
    /// ・Enabled --メロディの始まり--> マイクを使えれば Enabled のまま、使えなければ Disabled
    ///
    /// フレーズを録っている途中か（歌い終わりを待っている間も含む）は状態では持たない。
    /// PhraseRecorder が、弾き途中のフレーズの起点（CaptureStart）と、録っている数で表す。
    /// 録音の有効・無効とは別の時機で変わるため:
    /// ・有効でも、メロディの外では録っていない
    /// ・録音を止めて無効になった直後も、止める前のフレーズの切り出しを待っていることがある
    /// ・待ちは重なる（自動転調で和音パートが待ちより短いとき、Single を続けて押したときなど）
    /// 状態に足すと、これらの組み合わせをすべて状態として並べることになる。
    /// </summary>
    public abstract class RecordingState
    {
        /// <summary>録音しない。マイクも閉じている。</summary>
        public static readonly RecordingState Disabled = new DisabledState();

        /// <summary>マイクを開いていて、メロディが始まるたびに録音する。</summary>
        public static readonly RecordingState Enabled = new EnabledState();

        private RecordingState()
        {
        }

        /// <summary>
        /// 録音ボタンが押された。録音を始めるなら openMic を呼び（マイクを開けたら true を返す）、
        /// やめるなら closeMic を呼ぶ。次の状態を返す。
        /// </summary>
        public abstract RecordingState Toggle(Func<bool> openMic, Action closeMic);

        /// <summary>
        /// 使うマイクが選び直された。録音が有効なら openMic を呼んで新しいマイクで続ける
        /// （マイクを開けたら true を返す）。次の状態を返す。
        /// </summary>
        public abstract RecordingState ChangeMic(Func<bool> openMic);

        /// <summary>
        /// メロディが始まった。録音するなら ensureMic でマイクを使えるか確かめ（使えれば true を返す）、
        /// 使えれば onBegin を呼ぶ（起点を取る）。次の状態を返す。
        /// </summary>
        public abstract RecordingState BeginPhrase(Func<bool> ensureMic, Action onBegin);

        /// <summary>状態を伝える。表示の切り替えに使う。</summary>
        public abstract void Describe(Action onDisabled, Action onEnabled);

        private sealed class DisabledState : RecordingState
        {
            public override RecordingState Toggle(Func<bool> openMic, Action closeMic)
            {
                return openMic() ? Enabled : this;
            }

            public override RecordingState ChangeMic(Func<bool> openMic)
            {
                return this;
            }

            public override RecordingState BeginPhrase(Func<bool> ensureMic, Action onBegin)
            {
                return this;
            }

            public override void Describe(Action onDisabled, Action onEnabled)
            {
                onDisabled();
            }
        }

        private sealed class EnabledState : RecordingState
        {
            public override RecordingState Toggle(Func<bool> openMic, Action closeMic)
            {
                closeMic();
                return Disabled;
            }

            public override RecordingState ChangeMic(Func<bool> openMic)
            {
                return openMic() ? this : Disabled;
            }

            public override RecordingState BeginPhrase(Func<bool> ensureMic, Action onBegin)
            {
                if (!ensureMic())
                {
                    return Disabled;
                }
                onBegin();
                return this;
            }

            public override void Describe(Action onDisabled, Action onEnabled)
            {
                onEnabled();
            }
        }
    }
}
