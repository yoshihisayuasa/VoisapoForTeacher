namespace Assets.Scripts.UI.MelodyUI
{
    /// <summary>
    /// 再生時に何を鳴らすか（伴奏・ピアノ）の設定。
    /// </summary>
    public readonly struct PlayModeSettings
    {
        /// <summary>伴奏（和音とメトロノーム）を鳴らすか。</summary>
        public bool PlayAccompaniment { get; }
        public bool PlayPiano { get; }

        private PlayModeSettings(bool playAccompaniment, bool playPiano)
        {
            PlayAccompaniment = playAccompaniment;
            PlayPiano = playPiano;
        }

        /// <summary>先生側ではすべて鳴らす。生徒側では鳴らさないが、イヤホンモードなら伴奏だけ鳴らす。</summary>
        public static PlayModeSettings FromFlags(bool isTeacherSide, bool earphoneOn)
        {
            return new PlayModeSettings(isTeacherSide || earphoneOn, isTeacherSide);
        }
    }
}
