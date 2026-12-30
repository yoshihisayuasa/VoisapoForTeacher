namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// 自動キー変更の方向。
    /// </summary>
    public enum AutoKeyChangeState
    {
        None,
        Up,
        Down,
    }

    /// <summary>
    /// 自動キー変更の移調ルール。
    /// ループ1周ごとは半音±1、再生中の Up↔Down 反転時は半音±2 移調する。
    /// </summary>
    public static class AutoKeyChangeStateExtensions
    {
        /// <summary>
        /// ループ再生1周ごとの移調量。自動キー変更しない（None）なら false を返し、step は null になる。
        /// </summary>
        public static bool TryGetLoopStep(this AutoKeyChangeState state, out Interval step)
        {
            step = state switch
            {
                AutoKeyChangeState.Up => new Interval(1),
                AutoKeyChangeState.Down => new Interval(-1),
                _ => null,
            };
            return step != null;
        }

        /// <summary>
        /// previous からの Up↔Down 反転なら、即時移調する量を返す。
        /// 反転でなければ false を返し、step は null になる。
        /// </summary>
        public static bool TryGetDirectionSwapStep(this AutoKeyChangeState current, AutoKeyChangeState previous, out Interval step)
        {
            step = (previous, current) switch
            {
                (AutoKeyChangeState.Down, AutoKeyChangeState.Up) => new Interval(2),
                (AutoKeyChangeState.Up, AutoKeyChangeState.Down) => new Interval(-2),
                _ => null,
            };
            return step != null;
        }
    }
}
