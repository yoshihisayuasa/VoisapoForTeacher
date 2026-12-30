using R3;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// イヤホンモード管理クラス（シングルトン）
    /// 他クラスにイヤホンモードの状態を提供する
    /// </summary>
    public class EarphoneModeManager
    {
        public static EarphoneModeManager Instance { get; } = new EarphoneModeManager();
        private readonly ReactiveProperty<bool> _mode = new(false);
        public Observable<bool> Mode => _mode;

        /// <summary>
        /// 現在のイヤホンモード状態
        /// </summary>
        public bool EarphoneMode => _mode.Value;

        public void Toggle()
        {
            SetMode(!_mode.Value);
        }

        // UI 層などから呼び出す設定 API（Infra -> UI の依存を排除）
        // 生徒の在室は見ない。イヤホンを着けているかは先生側の環境なので、生徒が入る前に決めておけるし、
        // 退室・再入室をまたいでもそのまま使える（生徒がいない間は先生が鳴らすので、実際の音には影響しない）。
        public void SetMode(bool on)
        {
            _mode.Value = on;
        }
    }
}
