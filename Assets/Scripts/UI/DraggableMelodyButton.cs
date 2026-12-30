using Assets.Scripts.Domain.Entities;
using Assets.Scripts.UI.MelodyUI;
using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    [RequireComponent(typeof(Button))]
    public sealed class DraggableMelodyButton : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private MelodyListBuilder _builder;
        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;
        private RectTransform _dragRoot;
        private Button _button;
        private Transform _currentSlot;

        public SavedMelody Entry { get; private set; }

        public void Initialize(SavedMelody entry, MelodyListBuilder builder, Transform slot)
        {
            Entry = entry;
            _builder = builder;

            _rectTransform = transform as RectTransform;
            _canvasGroup = GetComponent<CanvasGroup>();
            _button = GetComponent<Button>();

            var canvas = GetComponentInParent<Canvas>();
            _dragRoot = canvas.transform as RectTransform;

            MelodyManager.Instance.MelodyChanged.Subscribe(UpdateColor).AddTo(this);
            UpdateColor(MelodyManager.Instance.CurrentMelody);

            SetSlot(slot);
        }

        private void UpdateColor(Melody selected)
        {
            _button.image.color = AppColors.ActiveOrWhite(selected == Entry.Melody);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _canvasGroup.blocksRaycasts = false;
            transform.SetParent(_dragRoot, true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _dragRoot, eventData.position, eventData.pressEventCamera, out var localPoint))
            {
                _rectTransform.anchoredPosition = localPoint;
            }
        }

        /// <summary>
        /// 受け取り先（枠・ゴミ箱）のない場所で離したら元の枠へ戻す。受け取り先があれば、その OnDrop に任せる。
        /// pointerEnter は Canvas 外でドロップすると null になる
        /// </summary>
        public void OnEndDrag(PointerEventData eventData)
        {
            _canvasGroup.blocksRaycasts = true;
            var pointed = eventData.pointerEnter;
            if (pointed == null || pointed.GetComponentInParent<IDropHandler>() == null)
            {
                ResetToDragStart();
            }
        }

        /// <summary>ドラッグを始める前に slot に入っていたか。</summary>
        public bool IsFrom(Transform slot)
        {
            return _currentSlot == slot;
        }

        public void ResetToDragStart()
        {
            SetSlot(_currentSlot);
        }

        public void SetSlot(Transform slot)
        {
            _currentSlot = slot;
            transform.SetParent(slot, false);
            _rectTransform.anchoredPosition = Vector2.zero;
            Entry.SetPosition(_builder.GetSlotIndex(slot));
        }
    }
}
