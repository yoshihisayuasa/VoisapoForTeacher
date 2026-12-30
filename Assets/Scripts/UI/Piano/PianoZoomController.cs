
using Assets.Scripts.Domain.ValueObjects;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI.Piano
{
    /// <summary>
    /// ピアノ鍵盤の拡大縮小（ズーム）の見た目への適用。
    /// - PianoScaleManager が持つ倍率を ScrollRect の content のスケール（X のみ）へ反映する
    /// - ズーム時は常にビューポート中央をフォーカスしてスクロール位置を補正
    /// - Ctrl + マウスホイールでズーム
    /// </summary>
    public sealed class PianoZoomController : MonoBehaviour
    {
        [SerializeField] private ScrollRect _scrollRect;
        private const float _wheelSensitivity = 0.02f;

        private void Start()
        {
            // 復元はスケールを当てるだけにする。レイアウト確定前は viewport.rect.width が
            // 当てにならず、スクロール位置の補正計算が成立しないため。
            _scrollRect.content.localScale = new Vector3(PianoScaleManager.Instance.Scale.Value, 1f, 1f);

            PianoScaleManager.Instance.ScaleChanged
                .Subscribe(ApplyScale)
                .AddTo(this);
        }

        private void Update()
        {
            float wheel = ScrollWheelInput.ReadScroll() * _wheelSensitivity;

            if (ScrollWheelInput.IsCtrlOrCommandPressed() && Mathf.Abs(wheel) > 0.0f)
            {
                PianoScaleManager.Instance.Zoom(wheel);
            }
        }

        private void ApplyScale(PianoScale scale)
        {
            var content = _scrollRect.content;
            float halfViewport = _scrollRect.viewport.rect.width / 2f;

            // いま画面の中央にある位置を、倍率を掛ける前の content 上の位置で控えておく。
            float currentLeft = _scrollRect.horizontalNormalizedPosition * ScrollRectGeometry.ScrollableWidth(_scrollRect);
            float centerX = (currentLeft + halfViewport) / content.localScale.x;

            content.localScale = new Vector3(scale.Value, 1f, 1f);

            // 控えた位置がまた中央に来るようにスクロールする。
            float scrollable = ScrollRectGeometry.ScrollableWidth(_scrollRect);
            _scrollRect.horizontalNormalizedPosition = scrollable > 0f
                ? Mathf.Clamp01((centerX * scale.Value - halfViewport) / scrollable)
                : 0f;
        }
    }
}
