namespace Assets.Scripts.Domain.Modules
{
    /// <summary>
    /// ホイールの入力が遅れて届いたものかを見分けるためのルール。
    ///
    /// 時刻は引数で受け取り、Unity には依存しない（単体でテストできる）。
    /// </summary>
    public static class StaleWheelRule
    {
        /// <summary>
        /// 同じフレームで届いた入力の時刻が、これより離れていたら（秒）、先の入力は遅れて届いたとみなす。
        /// ふつうは 1 フレーム分（60fps で約 0.02 秒）しか離れない。
        /// </summary>
        private const double MaxGapSeconds = 0.1;

        /// <summary>
        /// ホイールの入力が、同じフレームで続けて届いた入力よりずっと前のものか。
        /// 現在の時刻と比べないのは、マウスの時刻が現在の時刻と数秒ずれることがあるため。
        /// </summary>
        public static bool IsStale(double wheelTime, double nextInputTime)
        {
            return nextInputTime - wheelTime > MaxGapSeconds;
        }
    }
}
