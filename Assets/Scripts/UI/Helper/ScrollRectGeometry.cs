using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// ScrollRect の content 内部（スケール・寸法）に踏み込む幾何計算の置き場。
    /// 「見た目上の幅 = width × scale」のルールはスクロール・ズーム・範囲可視化の3クラスが共有するため、
    /// 定義はここ1箇所だけが持つ。
    /// </summary>
    public static class ScrollRectGeometry
    {
        /// <summary>スケール適用後の content の見た目上の幅。</summary>
        public static float VisualContentWidth(ScrollRect scrollRect)
        {
            var content = scrollRect.content;
            return content.rect.width * content.localScale.x;
        }

        /// <summary>横にスクロールできる幅。content 全体が viewport に収まっていれば 0。</summary>
        public static float ScrollableWidth(ScrollRect scrollRect)
        {
            return Mathf.Max(0f, VisualContentWidth(scrollRect) - scrollRect.viewport.rect.width);
        }
    }
}
