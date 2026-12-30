using Assets.Scripts.Domain.ValueObjects;
using System.Collections.Generic;

namespace Assets.Scripts.UI.Piano
{
    /// <summary>
    /// 役割：選択鍵盤（根音）とハイライト範囲（Min/Max）の視覚状態管理。
    /// 選択とハイライトが同じ鍵盤に重なったときの色の優先順位は PianoKeyUI が解決する。
    /// </summary>
    public sealed class PianoKeyHighlighter
    {
        private readonly IReadOnlyDictionary<PianoNote, PianoKeyUI> _keys;
        private PianoKeyRange _highlightedRange;

        public PianoKeyHighlighter(IReadOnlyDictionary<PianoNote, PianoKeyUI> keys)
        {
            _keys = keys;
        }

        public PianoNote SelectedKey { get; private set; }

        public void SelectKey(PianoNote key)
        {
            if (SelectedKey != null)
            {
                _keys[SelectedKey].Deselect();
            }
            SelectedKey = key;
            _keys[key].Select();
        }

        public void SetHighlight(PianoKeyRange range)
        {
            ClearHighlight();

            _highlightedRange = range;

            _keys[range.Min].MarkAsRangeMin();
            _keys[range.Max].MarkAsRangeMax();
        }

        /// <summary>
        /// 現在のハイライト範囲（Min/Max）を解除する。再生可能範囲外のキーを選択したときに呼ぶ。
        /// </summary>
        public void ClearHighlight()
        {
            if (_highlightedRange is null) return;

            _keys[_highlightedRange.Min].ClearRangeEdge();
            _keys[_highlightedRange.Max].ClearRangeEdge();

            _highlightedRange = null;
        }
    }
}
