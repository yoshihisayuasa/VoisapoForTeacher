using Assets.Scripts.Domain.Entities;
using System.Collections.Generic;

namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// 弾き終えた1フレーズ＝「どのメロディを、どの根音で弾いたか」。
    /// 自動転調では周ごとに根音が変わるため、この2つは切り離すと後から復元できない。
    /// メロディ各音の鍵盤の並びまでここで解決し、受け取った側にメロディと根音を
    /// 組み合わせ直させない。
    /// </summary>
    public sealed class PlayedPhrase : ValueObject<PlayedPhrase>
    {
        private readonly Melody _melody;
        private readonly PianoNote _root;

        public PlayedPhrase(Melody melody, PianoNote root)
        {
            _melody = melody;
            _root = root;
        }

        /// <summary>メロディ各音が使う鍵盤と拍数を演奏順に。</summary>
        public IReadOnlyList<NoteVoicing> Voicings => _melody.NotesAt(_root);

        /// <summary>
        /// 同じメロディを同じ根音で弾いたフレーズを等しいとみなす。
        /// Melody は等価性を定義していないため、メロディは参照で比べる。
        /// </summary>
        protected override bool EqualsCore(PlayedPhrase other)
        {
            return ReferenceEquals(_melody, other._melody) && _root == other._root;
        }

        protected override int GetHashCodeCore()
        {
            return (_melody, _root).GetHashCode();
        }
    }
}
