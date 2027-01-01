using UnityEngine.InputSystem;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// マウスホイールと修飾キーの現在値を読む共通ヘルパー。
    /// ホイールスクロール（NonDraggableScrollRect）と Ctrl+ホイールズーム（PianoZoomController）が
    /// 同じ判定を重複実装しないための置き場。
    /// </summary>
    public static class ScrollWheelInput
    {
#if UNITY_WSA && !UNITY_EDITOR
        /// <summary>
        /// ホイール 1 目盛りで届く値。UWP では、Input System の設定（Uniform Across All Platforms）が効かず、
        /// Windows の生の値（120）がそのまま届く（Unity 6000.3.10f1 と 6000.3.22f1 で確認）。
        /// Unity を更新したら、まだ 120 のままかを確かめる。
        /// </summary>
        private const float ValuePerNotch = 120f;
#else
        /// <summary>ホイール 1 目盛りで届く値。</summary>
        private const float ValuePerNotch = 1f;
#endif

        /// <summary>マウスホイールの縦スクロール量（1 目盛りで 1）。マウス未接続なら 0。</summary>
        public static float ReadScroll()
        {
            var mouse = Mouse.current;
            return mouse != null ? mouse.scroll.ReadValue().y / ValuePerNotch : 0f;
        }

        /// <summary>Ctrl または Command が押されているか。キーボード未接続なら false。</summary>
        public static bool IsCtrlOrCommandPressed()
        {
            var kb = Keyboard.current;
            return kb != null &&
                   (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed ||
                    kb.leftCommandKey.isPressed || kb.rightCommandKey.isPressed);
        }
    }
}
