using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.UI.Piano;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 録音した1フレーズ。声だけを持っていても「何を弾いていたときの声か」が分からなくなるため、
    /// そのとき弾いていたフレーズ（テンポを含む）を一緒に抱え、鍵盤の動きごと聴き直せるようにする。
    ///
    /// 聴き直しでピアノの音は出さず、鍵盤の色だけを動かす。先生の端末で鳴らした音はマイクに
    /// 回り込んでクリップに入っているため、重ねると回り込みの遅れぶんずれた同じ音が2つ聴こえる。
    ///
    /// 鍵盤を鳴らす相手（PianoController）はUI層にあるため、このクラスもUI層に置く。
    /// </summary>
    public sealed class RecordedPhrase
    {
        private readonly AudioClip _clip;
        // 鍵盤の動きは、弾いたときのテンポ（フレーズが持つ）で進める。再生時に BPMManager を読み直すと、
        // 録音後にテンポを変えただけで鍵盤の動きが声からずれていく。声はもう録れた速さで固まっている。
        private readonly PlayedPhrase _phrase;

        public RecordedPhrase(AudioClip clip, PlayedPhrase phrase)
        {
            _clip = clip;
            _phrase = phrase;
        }

        /// <summary>
        /// 声とメロディの鍵盤の動きを同時に走らせる。録音区間はメロディパートの頭から始まるため、
        /// 同時に始めれば重なる。和音パートは録音に入っていないので飛ばす。
        ///
        /// 終わりは声のクリップが鳴り終わったとき。
        /// ・クリップには歌い終わりの遅れを見込んだ余白が付いており、Single のように長さを音符で
        ///   持たない種別では鍵盤の動きがすぐ終わる。音符の長さで終えると、声がまだ鳴っているのに
        ///   聴き直しが終わったことになる。
        /// ・メロディの途中で止めたフレーズは声が途中で切れている。鍵盤もそこで止め、声のない先まで動かさない。
        /// </summary>
        public IEnumerator Replay(PianoController piano, AudioSource source)
        {
            source.clip = _clip;
            source.Play();

            foreach (var voicing in _phrase.Voicings.TakeWhile(_ => source.isPlaying))
            {
                piano.Play(voicing.Key, isPlaySound: false);
                float end = Time.time + _phrase.SecondsOf(voicing);
                yield return new WaitWhile(() => source.isPlaying && Time.time < end);
                piano.StopAndMarkPlayed(voicing.Key);
            }

            yield return new WaitWhile(() => source.isPlaying);
        }

        /// <summary>
        /// 声のクリップを破棄する。新しいフレーズに差し替えたあと、前のフレーズに対して呼ぶ。
        /// クリップは録音のたびに作られ、Unity のオブジェクトなので参照が切れても GC では消えない。
        /// 破棄しないと、シーンを移るまで録ったフレーズが全部メモリに残る。
        /// </summary>
        public void Discard()
        {
            Object.Destroy(_clip);
        }
    }
}
