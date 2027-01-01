#if UNITY_WSA && !UNITY_EDITOR
using Assets.Scripts.Domain.Modules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// UWP では、ホイールを回した入力の一部がすぐに届かず、次にクリックしたときに、クリックの直前の入力として
    /// まとめて届くことがある（Unity 6000.3.10f1 で確認）。そのままだと、クリックしただけで鍵盤が動く。
    /// 遅れて届いたホイールの値を、アプリが読む前に打ち消す。
    /// </summary>
    internal static class UwpStaleScrollRemover
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            InputSystem.onEvent += CancelStaleScroll;
        }

        private static void CancelStaleScroll(InputEventPtr inputEvent, InputDevice device)
        {
            if (device is not Mouse mouse || !HasState(inputEvent))
            {
                return;
            }

            // ホイールの値はフレームごとに 0 に戻るので、残っていれば、同じフレームで先に届いた分。
            Vector2 received = mouse.scroll.ReadValue();
            if (received == Vector2.zero || !StaleWheelRule.IsStale(mouse.lastUpdateTime, inputEvent.time))
            {
                return;
            }

            // Input System は、この入力の値を先に届いた分へ足す。先に引いておくと、足したあとにこの入力の分だけが残る。
            Vector2 own = mouse.scroll.ReadValueFromEvent(inputEvent);
            mouse.scroll.WriteValueIntoEvent(own - received, inputEvent);
        }

        /// <summary>ボタンやホイールの値を持つ入力か。持たない入力（接続の通知など）から値を読むと例外になる。</summary>
        private static bool HasState(InputEventPtr inputEvent)
        {
            return inputEvent.IsA<StateEvent>() || inputEvent.IsA<DeltaStateEvent>();
        }
    }
}
#endif
