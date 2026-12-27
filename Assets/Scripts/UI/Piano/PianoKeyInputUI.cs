using Assets.Scripts.Domain.ValueObjects;
using R3;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Scripts.UI.Piano
{
    /// <summary>
    /// 鍵盤クリック・ホバーの入力検知（UI層）。先生・生徒どちらのビルドにも存在する。
    /// 検知結果の使われ方はビルドで異なる（PianoController参照）。
    /// </summary>
    public sealed class PianoKeyInputUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IDragHandler
    {
        private readonly Subject<PianoNote> _onClickKeySubject = new();
        private readonly Subject<PianoNote> _onPointerUpSubject = new();
        private readonly Subject<PianoNote> _onPointerEnterSubject = new();

        private PianoKeyUI _keyUI;

        public Observable<PianoNote> OnClickKeyAsObservable => _onClickKeySubject;
        public Observable<PianoNote> OnPointerUpAsObservable => _onPointerUpSubject;
        public Observable<PianoNote> OnPointerEnterAsObservable => _onPointerEnterSubject;

        private void Awake()
        {
            _keyUI = GetComponent<PianoKeyUI>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _onClickKeySubject.OnNext(_keyUI.Note);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _onPointerUpSubject.OnNext(_keyUI.Note);
        }

        /// <summary>
        /// 何もしないが、消さないこと。ドラッグの相手を鍵盤自身にするために受け取る。
        /// 受け取らないと親の ScrollRect がドラッグの相手になり、押したまま少し動かしただけで、
        /// まだ離していないのに OnPointerUp が呼ばれて音が止まる。
        /// </summary>
        public void OnDrag(PointerEventData eventData)
        {
        }

        /// <summary>
        /// マウスを動かして鍵盤に乗ったときだけ通知する。
        /// マウスが止まっていても、スクロールやズームで鍵盤のほうがカーソルの下に来ると呼ばれる。
        /// それも通知すると、自動スクロールのたびに根音が選び直されてしまう。
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!eventData.IsPointerMoving())
            {
                return;
            }
            _onPointerEnterSubject.OnNext(_keyUI.Note);
        }

        private void OnDestroy()
        {
            _onClickKeySubject.Dispose();
            _onPointerUpSubject.Dispose();
            _onPointerEnterSubject.Dispose();
        }
    }
}
