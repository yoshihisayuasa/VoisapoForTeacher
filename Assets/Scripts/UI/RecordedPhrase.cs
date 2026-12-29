using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.UI.Piano;
using System.Collections;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 録音した1フレーズ。声だけを持っていても「何を弾いていたときの声か」が分からなくなるため、
    /// そのとき弾いていたフレーズを一緒に抱え、聴き直すときに録音したときのキーの鍵盤を表示する。
    ///
    /// 鍵盤は動かさず、使った鍵盤に色を付けるだけにする。声はスピーカーとマイクの遅れぶんずれて録れ、
    /// 遅れは機器ごとに違うため、動かしても声と合わせられない。
    ///
    /// ピアノの音も出さない。先生の端末で鳴らした音はマイクに回り込んでクリップに入っているため、
    /// 重ねると遅れぶんずれた同じ音が2つ聴こえる。
    ///
    /// 鍵盤を表示する相手（PianoController）はUI層にあるため、このクラスもUI層に置く。
    /// </summary>
    public sealed class RecordedPhrase
    {
        // 音の出力先が変わると、スクリプトで作ったクリップは声を失い、入れ直すこともできない（Unity の仕様）。
        // 鳴らすたびにクリップを作り直せるよう、声のデータそのものを持つ。
        private readonly float[] _samples;
        private readonly int _channels;
        private readonly int _frequency;
        private readonly PlayedPhrase _phrase;
        private AudioClip _clip;

        public RecordedPhrase(AudioClip clip, PlayedPhrase phrase)
        {
            _samples = new float[clip.samples * clip.channels];
            clip.GetData(_samples, 0);
            _channels = clip.channels;
            _frequency = clip.frequency;
            _phrase = phrase;
            _clip = clip;
        }

        /// <summary>
        /// 録音したときのキーで鍵盤を表示し、声を最後まで鳴らす。鍵盤の色は鳴り終わっても残す。
        /// </summary>
        public IEnumerator Replay(PianoController piano, AudioSource source)
        {
            piano.ShowPlayed(_phrase.Root, _phrase.Keys);

            RecreateClip();
            source.clip = _clip;
            source.Play();
            yield return new WaitWhile(() => source.isPlaying);
        }

        private void RecreateClip()
        {
            Discard();
            _clip = AudioClip.Create("RecordedPhrase", _samples.Length / _channels, _channels, _frequency, false);
            _clip.SetData(_samples, 0);
        }

        /// <summary>
        /// 声のクリップを破棄する。新しいフレーズに差し替えたあと、前のフレーズに対して呼ぶ。
        /// クリップは録音と聞き返しのたびに作られ、Unity のオブジェクトなので参照が切れても GC では消えない。
        /// 破棄しないと、シーンを移るまで録ったフレーズが全部メモリに残る。
        /// </summary>
        public void Discard()
        {
            Object.Destroy(_clip);
        }
    }
}
