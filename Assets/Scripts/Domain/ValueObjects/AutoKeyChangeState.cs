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
            switch (state)
            {
                case AutoKeyChangeState.Up:
                    step = new Interval(1);
                    return true;
                case AutoKeyChangeState.Down:
                    step = new Interval(-1);
                    return true;
                default:
                    step = null;
                    return false;
            }
        }

        /// <summary>
        /// previous からの Up↔Down 反転なら、即時移調する量を返す。
        /// 反転でなければ false を返し、step は null になる。
        /// </summary>
        public static bool TryGetDirectionSwapStep(this AutoKeyChangeState current, AutoKeyChangeState previous, out Interval step)
        {
            if (!current.IsOppositeOf(previous))
            {
                step = null;
                return false;
            }

            step = new Interval(current == AutoKeyChangeState.Up ? +2 : -2);
            return true;
        }

        private static bool IsOppositeOf(this AutoKeyChangeState current, AutoKeyChangeState previous)
        {
            return (previous == AutoKeyChangeState.Up && current == AutoKeyChangeState.Down) ||
                   (previous == AutoKeyChangeState.Down && current == AutoKeyChangeState.Up);
        }
    }
}
