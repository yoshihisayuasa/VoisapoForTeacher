namespace Assets.Scripts.Domain.StaticValues
{
    /// <summary>
    /// フレーズ録音のルール。
    /// </summary>
    public static class RecordingRules
    {
        /// <summary>1フレーズあたりの録音上限秒数。</summary>
        public const int MaxPhraseSec = 30;

        /// <summary>録音のサンプリングレート（Hz）。</summary>
        public const int SampleRate = 44100;

        /// <summary>
        /// 先生の再生が終わってから録音を締めるまでの秒数。
        /// 生徒は Bluetooth スピーカーから遅れて出る伴奏に合わせて歌い、その声もマイクに遅れて入るため、
        /// 弾き終わりで即座に切ると歌い終わりが欠ける。
        /// 対面レッスン前提（オンラインは非サポート）。伸びても末尾に余白が入るだけなので少し余裕を持たせる。
        /// 内訳：Bluetooth スピーカー 0.3 ＋ マイク入力 0.1 ＋ 余裕 0.1。
        /// </summary>
        public const float CaptureTailSec = 0.5f;
    }
}
