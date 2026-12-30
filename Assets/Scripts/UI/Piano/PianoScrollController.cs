using Assets.Scripts.UI;
using Assets.Scripts.UI.Piano;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public sealed class PianoScrollController : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    [SerializeField] private ScrollRect pianoScrollRect;
    [SerializeField] private RectTransform miniMapRect;
    [SerializeField] private RectTransform miniMapViewRect;
    [SerializeField] private RectTransform leftDarkOverlay;
    [SerializeField] private RectTransform rightDarkOverlay;
    [SerializeField] private Button octaveUpButton;
    [SerializeField] private Button octaveDownButton;

    private float _prevDragLocalX = 0f;

    private IEnumerator Start()
    {
        // スクロール位置が変わると、同じフレームのうちに ScrollRect が通知する。
        pianoScrollRect.onValueChanged.AddListener(_ => UpdateViewRect());
        octaveUpButton.onClick.AddListener(() => ScrollByKeys(12));
        octaveDownButton.onClick.AddListener(() => ScrollByKeys(-12));

        yield return null;
        Canvas.ForceUpdateCanvases();
        UpdateViewRect();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!TryGetMiniMapX(eventData, out float x))
        {
            return;
        }
        _prevDragLocalX = x;

        float localX = x - miniMapRect.rect.x;
        float barWidth = miniMapViewRect.rect.width;
        float barLeft = miniMapViewRect.anchoredPosition.x;
        if (localX < barLeft || localX > barLeft + barWidth)
        {
            MoveBarTo(localX - barWidth / 2f);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!TryGetMiniMapX(eventData, out float x))
        {
            return;
        }

        float deltaX = x - _prevDragLocalX;
        _prevDragLocalX = x;
        MoveBarTo(pianoScrollRect.horizontalNormalizedPosition * BarTravel + deltaX);
    }

    private bool TryGetMiniMapX(PointerEventData eventData, out float x)
    {
        bool isInside = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            miniMapRect, eventData.position, eventData.pressEventCamera, out var localPoint);
        x = localPoint.x;
        return isInside;
    }

    /// <summary>ミニマップの枠が動ける幅。</summary>
    private float BarTravel => miniMapRect.rect.width - miniMapViewRect.rect.width;

    private void MoveBarTo(float barLeft)
    {
        // 鍵盤全体が画面に収まっていれば、枠は動かせない。
        if (BarTravel <= 0.0001f)
        {
            return;
        }
        pianoScrollRect.horizontalNormalizedPosition = Mathf.Clamp01(barLeft / BarTravel);
    }

    private void ScrollByKeys(int keyCount)
    {
        float contentWidth = ScrollRectGeometry.VisualContentWidth(pianoScrollRect);
        float scrollable = contentWidth - pianoScrollRect.viewport.rect.width;
        if (scrollable <= 0f)
        {
            return;
        }

        float singleKeyWidth = contentWidth / PianoController.Instance.KeyCount;
        float delta = keyCount * singleKeyWidth / scrollable;
        pianoScrollRect.horizontalNormalizedPosition =
            Mathf.Clamp01(pianoScrollRect.horizontalNormalizedPosition + delta);
    }

    /// <summary>
    /// ミニマップ更新。viewRect は左端アンカー・左端ピボット前提。
    /// </summary>
    private void UpdateViewRect()
    {
        float contentWidth = ScrollRectGeometry.VisualContentWidth(pianoScrollRect);
        float viewportWidth = pianoScrollRect.viewport.rect.width;
        float miniMapWidth = miniMapRect.rect.width;

        if (contentWidth <= 0f || miniMapWidth <= 0f)
        {
            return;
        }

        float ratio = Mathf.Clamp01(viewportWidth / contentWidth);
        float posRange = Mathf.Max(0f, miniMapWidth - ratio * miniMapWidth);
        float normalized = Mathf.Clamp01(pianoScrollRect.horizontalNormalizedPosition);
        float pos = normalized * posRange;

        float viewRectWidth = ratio * miniMapWidth;
        miniMapViewRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, viewRectWidth);
        miniMapViewRect.anchoredPosition = new Vector2(pos, miniMapViewRect.anchoredPosition.y);

        float rightStart = pos + viewRectWidth;
        leftDarkOverlay.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, pos);
        rightDarkOverlay.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, miniMapWidth - rightStart);
    }
}
