using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI.Piano
{
    /// <summary>
    /// ScrollRect 上の任意のキー範囲を画面内に収める（または中央に置く）計算を担う静的クラス。
    /// 鍵盤全体が viewport に収まっているときは、どちらも 0f を返す。
    /// </summary>
    public static class ScrollRectRangeVisualizer
    {
        /// <summary>
        /// minKey から maxKey までの範囲が viewport に収まるための
        /// horizontalNormalizedPosition を計算して返す。
        /// 既に表示範囲内であれば今の位置をそのまま返す。
        /// </summary>
        public static float CalcNormalizedPosition(ScrollRect scrollRect, RectTransform minKey, RectTransform maxKey)
        {
            float scrollable = ScrollRectGeometry.ScrollableWidth(scrollRect);
            if (scrollable <= 0f)
            {
                return 0f;
            }

            float current = scrollRect.horizontalNormalizedPosition;
            float currentLeft = current * scrollable;
            float currentRight = currentLeft + scrollRect.viewport.rect.width;

            var (minLeft, _) = VisualEdgesOf(minKey, scrollRect.content);
            var (_, maxRight) = VisualEdgesOf(maxKey, scrollRect.content);
            if (currentLeft <= minLeft && maxRight <= currentRight)
            {
                return current;
            }

            return CalcCenteredNormalizedPosition(scrollRect, minKey, maxKey);
        }

        /// <summary>
        /// minKey の中心と maxKey の中心の中間が viewport の中央に来るための
        /// horizontalNormalizedPosition を計算して返す。
        /// 鍵盤の端より先は見せられないので、端に近い範囲は中央に来ないことがある。
        /// </summary>
        public static float CalcCenteredNormalizedPosition(ScrollRect scrollRect, RectTransform minKey, RectTransform maxKey)
        {
            float scrollable = ScrollRectGeometry.ScrollableWidth(scrollRect);
            if (scrollable <= 0f)
            {
                return 0f;
            }

            var (minLeft, minRight) = VisualEdgesOf(minKey, scrollRect.content);
            var (maxLeft, maxRight) = VisualEdgesOf(maxKey, scrollRect.content);
            float rangeCenter = (minLeft + minRight + maxLeft + maxRight) / 4f;

            float desiredLeft = rangeCenter - scrollRect.viewport.rect.width / 2f;
            return Mathf.Clamp01(desiredLeft / scrollable);
        }

        /// <summary>鍵盤の左端と右端の、content の左端から測った見た目上の位置。</summary>
        private static (float left, float right) VisualEdgesOf(RectTransform key, RectTransform content)
        {
            var corners = new Vector3[4];
            key.GetWorldCorners(corners);
            return (ToVisualX(corners[0]), ToVisualX(corners[2]));

            float ToVisualX(Vector3 worldPoint)
            {
                float pivotOffset = content.rect.width * content.pivot.x;
                return (content.InverseTransformPoint(worldPoint).x + pivotOffset) * content.localScale.x;
            }
        }
    }
}
