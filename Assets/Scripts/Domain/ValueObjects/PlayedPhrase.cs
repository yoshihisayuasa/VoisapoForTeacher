using Assets.Scripts.Domain.Entities;
using System.Collections.Generic;

namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// 弾いた1フレーズ＝「どのメロディを、どの根音で、どのテンポで弾いたか」。
    /// 自動転調では周ごとに根音が変わるため、メロディと根音は切り離すと後から復元できない。
    /// テンポも弾いた時点のものを持つ。あとから読み直すと、その間に変えられたテンポを拾ってしまう。
    /// メロディ各音の鍵盤の並びと長さまでここで解決し、受け取った側に組み合わせ直させない。
    /// </summary>
    public sealed class PlayedPhrase : ValueObject<PlayedPhrase>
    {
        private readonly Melody _melody;
        private readonly PianoNote _root;
        private readonly BPM _bpm;

        public PlayedPhrase(Melody melody, PianoNote root, BPM bpm)
        {
            _melody = melody;
            _root = root;
            _bpm = bpm;
        }

        /// <summary>メロディ各音が使う鍵盤と拍数を演奏順に。</summary>
        public IReadOnlyList<NoteVoicing> Voicings => _melody.NotesAt(_root);

        /// <summary>弾いたときのテンポで、その音が鳴っていた秒数。</summary>
        public float SecondsOf(NoteVoicing voicing)
        {
            return _bpm.SecondPerBeat * voicing.Beats;
        }

        /// <summary>
        /// 同じメロディを同じ根音・同じテンポで弾いたフレーズを等しいとみなす。
        /// Melody は等価性を定義していないため、メロディは参照で比べる。
        /// </summary>
        protected override bool EqualsCore(PlayedPhrase other)
        {
            return ReferenceEquals(_melody, other._melody) && _root == other._root && _bpm == other._bpm;
        }

        protected override int GetHashCodeCore()
        {
            return (_melody, _root, _bpm).GetHashCode();
        }
    }
}
