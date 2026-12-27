using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts.UI.Piano
{
    /// <summary>
    /// キーボードによる鍵盤操作（選択移動・選択中鍵盤の再生／離鍵）。
    /// 先生ビルドにのみ存在し、生徒ビルドではAwakeで自身を破棄する。
    /// メロディ作成シーンでは名前入力とショートカットが衝突するため、このコンポーネントは
    /// DontDestroyOnLoad されないシーンローカルなオブジェクトに配置し、TeacherMain シーンに
    /// のみ存在させる（シーン遷移で自然に破棄・再生成され、判定コードを持たない）。
    /// </summary>
    public sealed class PianoKeyboardInput : MonoBehaviour
    {
        private bool _isHolding;

        private void Awake()
        {
            if (!AppMode.IsTeacher)
            {
                Destroy(this);
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            var piano = PianoController.Instance;

            if (kb.sKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame) piano.MoveSelection(-1);
            if (kb.fKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame) piano.MoveSelection(1);
            if (kb.aKey.wasPressedThisFrame || kb.hKey.wasPressedThisFrame) piano.MoveSelection(-6);
            if (kb.gKey.wasPressedThisFrame || kb.semicolonKey.wasPressedThisFrame) piano.MoveSelection(6);

            var selected = piano.SelectedKey;
            if (selected == null) return;

            // 離したかどうかは、離した瞬間ではなく「もう押されていないか」で見る。
            // 押したまま別のウィンドウへ移ったときは、離した瞬間を拾えず、押しっぱなしの扱いになってしまう。
            if (kb.dKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame)
            {
                _isHolding = true;
                piano.PressKey(selected);
            }
            else if (_isHolding && !kb.dKey.isPressed && !kb.kKey.isPressed)
            {
                _isHolding = false;
                piano.ReleaseKey(selected);
            }
        }
    }
}
