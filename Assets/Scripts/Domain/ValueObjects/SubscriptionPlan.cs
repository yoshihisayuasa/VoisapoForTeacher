namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// 購読プラン。月額と年額の2つを提供する。
    /// プランごとに違う値（価格・ストアの ID など）は、呼び出し側がプランを読んで分岐せず、
    /// 月額・年額の両方を渡してプラン自身に選ばせる。
    /// インスタンスはここに並ぶ2つだけで、外からは作れない。
    /// </summary>
    public abstract class SubscriptionPlan
    {
        public static readonly SubscriptionPlan Monthly = new MonthlyPlan();

        public static readonly SubscriptionPlan Yearly = new YearlyPlan();

        private SubscriptionPlan()
        {
        }

        /// <summary>月額・年額のうち、このプランに当たるほうを返す。</summary>
        public abstract T Choose<T>(T monthly, T yearly);

        private sealed class MonthlyPlan : SubscriptionPlan
        {
            public override T Choose<T>(T monthly, T yearly)
            {
                return monthly;
            }
        }

        private sealed class YearlyPlan : SubscriptionPlan
        {
            public override T Choose<T>(T monthly, T yearly)
            {
                return yearly;
            }
        }
    }
}
