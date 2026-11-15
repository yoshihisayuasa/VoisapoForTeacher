namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// ストアから取得した、ローカライズ済みの購読プラン価格。
    /// 価格はストアが正であり、アプリ側にハードコードしない。
    /// </summary>
    public sealed class PlanPrices : ValueObject<PlanPrices>
    {
        /// <summary>価格を取得できなかったプランの表示。</summary>
        private const string UnavailableText = "--";

        /// <summary>ストアへ問い合わせできなかったとき。</summary>
        public static PlanPrices Unavailable { get; } = new PlanPrices(null, null);

        private readonly string _monthly;
        private readonly string _yearly;

        /// <param name="monthly">月額の価格。取得できなかった場合は null。</param>
        /// <param name="yearly">年額の価格。取得できなかった場合は null。</param>
        public PlanPrices(string monthly, string yearly)
        {
            _monthly = monthly ?? UnavailableText;
            _yearly = yearly ?? UnavailableText;
        }

        public string PriceOf(SubscriptionPlan plan)
        {
            return plan == SubscriptionPlan.Monthly ? _monthly : _yearly;
        }

        protected override bool EqualsCore(PlanPrices other)
        {
            return _monthly == other._monthly && _yearly == other._yearly;
        }

        protected override int GetHashCodeCore()
        {
            return (_monthly, _yearly).GetHashCode();
        }
    }
}
