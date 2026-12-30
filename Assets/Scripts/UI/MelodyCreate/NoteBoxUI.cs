using Assets.Scripts.Domain.ValueObjects;
using TMPro;
using UnityEngine;

namespace Assets.Scripts.UI.MelodyCreate
{
    /// <summary>
    /// 1つのステップボックス。押した鍵の名前を表示する。
    /// </summary>
    public sealed class NoteBoxUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;

        public void SetEntry(DraftNote entry)
        {
            _label.text = entry?.DisplayText ?? "";
        }

        public void ShowArrow()
        {
            _label.text = "→";
        }
    }
}
