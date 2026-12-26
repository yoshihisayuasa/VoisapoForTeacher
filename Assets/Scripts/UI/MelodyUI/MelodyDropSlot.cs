using ExitGames.Client.Photon;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Scripts.UI
{
    public sealed class MelodyDropSlot : MonoBehaviour, IDropHandler
    {
        private MelodyListBuilder _builder;
        [SerializeField] private int _slotIndex = -1;

        public void Initialize(MelodyListBuilder builder, int slotIndex)
        {
            _builder = builder;
            _slotIndex = slotIndex;
        }

        /// <summary>
        ///ドラッグ中のオブジェクトがこのスロット上でドロップされた瞬間に呼ばれる。
        ///Unity の IDropHandler によって、EventSystem が自動で呼び出します。
        ///このとき、eventData.pointerDrag がドラッグ中の UI（DraggableMelodyButton）です。
        /// </summary>
        /// <param name="eventData"></param>
        public void OnDrop(PointerEventData eventData)
        {
            // ミニマップや音量スライダーのドラッグを枠の上で離したときも呼ばれるため、メロディ以外は無視する。
            if (!eventData.pointerDrag.TryGetComponent<DraggableMelodyButton>(out var item))
            {
                return;
            }
            _builder.HandleDrop(item, _slotIndex);
        }
    }
}