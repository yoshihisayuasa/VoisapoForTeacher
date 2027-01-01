namespace Assets.Scripts.Domain.Modules
{
    /// <summary>
    /// 入力についている時刻が壊れていたら、使える時刻に直すためのルール。
    /// Input System は、機器ごとに最後の入力の時刻を覚え、それより古い入力を捨てる。
    /// はるか未来の時刻を一度でも覚えると、その機器の入力はアプリを起動し直すまで届かなくなる。
    ///
    /// 時刻は引数で受け取り、Unity には依存しない（単体でテストできる）。
    /// </summary>
    public static class InputTimestampRule
    {
        /// <summary>
        /// 現在よりこれ以上先の時刻（秒）は、壊れているとみなす。
        /// 正常なマウスの時刻も、現在の時刻と数秒ずれることがあるため、余裕を大きく取る。
        /// </summary>
        private const double MaxFutureSeconds = 24 * 60 * 60;

        /// <summary>
        /// 正常な時刻ならそのまま返し、壊れていれば、その機器の直前の入力と同じ時刻を返す。
        /// 現在の時刻に直さないのは、機器の時刻が現在より遅れていると、次の正常な入力が捨てられるため。
        /// </summary>
        public static double Correct(double eventTime, double now, double previousEventTime)
        {
            // 数値でない時刻（NaN）はどの比較も成り立たないので、壊れている側に入る。
            bool isPlausible = eventTime < now + MaxFutureSeconds;
            return isPlausible ? eventTime : previousEventTime;
        }
    }
}
