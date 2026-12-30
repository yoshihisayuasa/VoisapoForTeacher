using UnityEngine;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// マイクから切り出した声のデータ。
    /// 音の出力先が変わると、スクリプトで作ったクリップは声を失い、入れ直すこともできない（Unity の仕様）。
    /// 鳴らすたびにクリップを作り直せるよう、クリップではなくデータそのものを持つ。
    /// </summary>
    public sealed class CapturedVoice
    {
        private readonly float[] _samples;
        private readonly int _channels;
        private readonly int _frequency;

        public CapturedVoice(float[] samples, int channels, int frequency)
        {
            _samples = samples;
            _channels = channels;
            _frequency = frequency;
        }

        /// <summary>声を鳴らすためのクリップを新しく作る。クリップは GC では消えないので、使い終えたら呼んだ側が破棄する。</summary>
        public AudioClip CreateClip()
        {
            var clip = AudioClip.Create("RecordedPhrase", _samples.Length / _channels, _channels, _frequency, false);
            clip.SetData(_samples, 0);
            return clip;
        }
    }
}
