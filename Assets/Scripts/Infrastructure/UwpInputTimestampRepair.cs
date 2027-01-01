#if UNITY_WSA && !UNITY_EDITOR
using Assets.Scripts.Domain.Modules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// UWP では、マウスの入力に壊れた時刻がついて届くことがある（Unity 6000.3.10f1 で確認）。
    /// そのままだと以後のクリックがすべて捨てられ、どのボタンも押せなくなるため、
    /// Input System が時刻を調べる前に直す。
    /// </summary>
    internal static class UwpInputTimestampRepair
    {
        /// <summary>最初の入力から直せるように、シーンを読み込む前に始める。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            InputSystem.onEvent += Repair;
        }

        private static void Repair(InputEventPtr inputEvent, InputDevice device)
        {
            // どの機器のものか分からない入力は、Input System が使わないので直さない。
            if (device == null)
            {
                return;
            }

            inputEvent.time = InputTimestampRule.Correct(inputEvent.time, InputState.currentTime, device.lastUpdateTime);
        }
    }
}
#endif
