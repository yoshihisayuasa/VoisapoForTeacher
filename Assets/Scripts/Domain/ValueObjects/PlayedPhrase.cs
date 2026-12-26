using Assets.Scripts.Domain.Entities;
using System.Collections.Generic;

namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// 弾いた1フレーズ＝「どのメロディを、どの根音で弾いたか」。
    /// 自動転調では周ごとに根音が変わるため、メロディと根音は切り離すと後から復元できない。
    /// 使った鍵盤までここで解決し、受け取った側に組み合わせ直させない。
    /// </summary>
    public sealed class PlayedPhrase : ValueObject<PlayedPhrase>
    {
        private readonly Melody _melody;

        /// <summary>弾いたときの根音。</summary>
        public PianoNote Root { get; }

        public PlayedPhrase(Melody melody, PianoNote root)
        {
            _melody = melody;
            Root = root;
        }

        /// <summary>弾いたときのキーで、歌う音の目安になる鍵盤（重複なし）。</summary>
        public IReadOnlyList<PianoNote> Keys => _melody.GuideKeysAt(Root);

        /// <summary>
        /// 同じメロディを同じ根音で弾いたフレーズを等しいとみなす。
        /// Melody は等価性を定義していないため、メロディは参照で比べる。
        /// </summary>
        protected override bool EqualsCore(PlayedPhrase other)
        {
            return ReferenceEquals(_melody, other._melody) && Root == other.Root;
        }

        protected override int GetHashCodeCore()
        {
            return (_melody, Root).GetHashCode();
        }
    }
}
