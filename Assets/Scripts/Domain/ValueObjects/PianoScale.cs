using System;

namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// ピアノ鍵盤の表示倍率（範囲外は Min〜Max に丸めて保持する）
    /// </summary>
    public sealed class PianoScale : ValueObject<PianoScale>
    {
        public const float Min = 0.5f;
        public const float Max = 2.0f;

        /// <summary>保存された倍率が無いときに使う既定の倍率。</summary>
        public const float Default = 1.0f;

        public float Value { get; }

        public PianoScale(float value)
        {
            Value = Math.Clamp(value, Min, Max);
        }

        /// <summary>
        /// 現在の倍率を e^delta 倍した新しい倍率を返す（結果は Min〜Max に丸められる）。
        /// 掛け算なので、今の倍率に関係なく同じ delta なら同じ割合で拡大縮小する。
        /// また +delta と -delta で元の倍率に戻る。delta が小さければ約 (1 + delta) 倍。
        /// </summary>
        public PianoScale Zoom(float delta)
        {
            return new PianoScale(Value * MathF.Exp(delta));
        }

        protected override bool EqualsCore(PianoScale other) => Value.Equals(other.Value);
        protected override int GetHashCodeCore() => Value.GetHashCode();
    }
}
