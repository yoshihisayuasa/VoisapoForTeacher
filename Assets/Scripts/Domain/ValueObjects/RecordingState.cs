using System;

namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// Record &amp; Play の録音状態。状態ごとの遷移と可否は状態自身が持ち、
    /// 呼び出し側は状態を読んで分岐せず、起きた出来事を伝えて次の状態を受け取る。
    /// インスタンスはここに並ぶ3つだけで、外からは作れない。
    ///
    /// 遷移:
    /// ・Disabled --クリック（マイクを開けたとき）--> Standby。開けなければ Disabled のまま
    /// ・Standby / Recording --クリック--> Disabled
    /// ・Standby / Recording --メロディ開始--> Recording（自動転調では周ごとに録り直す）
    /// ・Standby / Recording --再生終了（歌い終わりを待ったあと）--> Standby
    /// ・Disabled はメロディ開始・再生終了では変わらない
    /// ・録音デバイスの切り替えでは、どの状態からも Disabled に戻る（呼び出し側が Disabled を入れる）
    /// </summary>
    public abstract class RecordingState
    {
        /// <summary>録音しない。マイクも閉じている。</summary>
        public static readonly RecordingState Disabled = new DisabledState();

        /// <summary>マイクを開いて、メロディが始まるのを待っている。</summary>
        public static readonly RecordingState Standby = new StandbyState();

        /// <summary>フレーズを録音している。</summary>
        public static readonly RecordingState Recording = new CapturingState();

        private RecordingState()
        {
        }

        /// <summary>
        /// 録音したフレーズを聞き返してよいか。録音中は、これから上書きされるクリップを聴くことになるため不可。
        /// </summary>
        public abstract bool CanReplay { get; }

        /// <summary>
        /// 録音ボタンが押された。録音を始めるなら openMic を呼び（マイクを開けたら true を返す）、
        /// やめるなら closeMic を呼ぶ。次の状態を返す。
        /// </summary>
        public abstract RecordingState Toggle(Func<bool> openMic, Action closeMic);

        /// <summary>
        /// メロディが始まった。録音するなら onBegin を呼ぶ。次の状態を返す。
        /// </summary>
        public abstract RecordingState BeginPhrase(Action onBegin);

        /// <summary>
        /// メロディを弾き終えた。録音中なら onCapture を呼ぶ（フレーズを切り出す）。状態は変わらない。
        /// </summary>
        public abstract void EndPhrase(Action onCapture);

        /// <summary>
        /// 再生が終わり、歌い終わりも待ち終えた。次の状態を返す。
        /// </summary>
        public abstract RecordingState EndSession();

        /// <summary>状態を伝える。表示の切り替えに使う。</summary>
        public abstract void Describe(Action onDisabled, Action onStandby, Action onRecording);

        private sealed class DisabledState : RecordingState
        {
            public override string ToString() => nameof(Disabled);

            public override bool CanReplay => true;

            public override RecordingState Toggle(Func<bool> openMic, Action closeMic)
            {
                return openMic() ? Standby : this;
            }

            public override RecordingState BeginPhrase(Action onBegin)
            {
                return this;
            }

            public override void EndPhrase(Action onCapture)
            {
            }

            public override RecordingState EndSession()
            {
                return this;
            }

            public override void Describe(Action onDisabled, Action onStandby, Action onRecording)
            {
                onDisabled();
            }
        }

        private sealed class StandbyState : RecordingState
        {
            public override string ToString() => nameof(Standby);

            public override bool CanReplay => true;

            public override RecordingState Toggle(Func<bool> openMic, Action closeMic)
            {
                closeMic();
                return Disabled;
            }

            public override RecordingState BeginPhrase(Action onBegin)
            {
                onBegin();
                return Recording;
            }

            public override void EndPhrase(Action onCapture)
            {
            }

            public override RecordingState EndSession()
            {
                return this;
            }

            public override void Describe(Action onDisabled, Action onStandby, Action onRecording)
            {
                onStandby();
            }
        }

        private sealed class CapturingState : RecordingState
        {
            public override string ToString() => nameof(Recording);

            public override bool CanReplay => false;

            public override RecordingState Toggle(Func<bool> openMic, Action closeMic)
            {
                closeMic();
                return Disabled;
            }

            public override RecordingState BeginPhrase(Action onBegin)
            {
                onBegin();
                return this;
            }

            public override void EndPhrase(Action onCapture)
            {
                onCapture();
            }

            public override RecordingState EndSession()
            {
                return Standby;
            }

            public override void Describe(Action onDisabled, Action onStandby, Action onRecording)
            {
                onRecording();
            }
        }
    }
}
