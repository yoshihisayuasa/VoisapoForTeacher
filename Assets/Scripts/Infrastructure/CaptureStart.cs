using System;
using UnityEngine;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// 1フレーズの録音の起点。起点ごとに値として持つので、締めを待っている間に次のフレーズが
    /// 起点を取り直しても、待っている側の起点は上書きされない。
    /// 弾き途中のフレーズがないときは None を持ち、切り出しても何も返さない。
    /// </summary>
    public abstract class CaptureStart
    {
        /// <summary>弾き途中のフレーズがない。切り出しても null を返す。</summary>
        public static readonly CaptureStart None = new NoStart();

        private CaptureStart()
        {
        }

        /// <summary>起点から現在までを切り出す。切り出せなければ null。</summary>
        public abstract AudioClip ExtractUntilNow();

        /// <summary>起点を取ってあれば onMarked を呼ぶ。None なら何もしない。</summary>
        public abstract void WhenMarked(Action onMarked);

        internal static CaptureStart At(MicrophoneCapture capture, AudioClip buffer, int position, double time)
        {
            return new MarkedStart(capture, buffer, position, time);
        }

        private sealed class NoStart : CaptureStart
        {
            public override AudioClip ExtractUntilNow()
            {
                return null;
            }

            public override void WhenMarked(Action onMarked)
            {
            }
        }

        private sealed class MarkedStart : CaptureStart
        {
            private readonly MicrophoneCapture _capture;

            // 起点を取ったときの録音バッファ。マイクを閉じた・開き直したかを見分けるために持つ。
            private readonly AudioClip _buffer;
            private readonly int _position;
            private readonly double _time;

            public MarkedStart(MicrophoneCapture capture, AudioClip buffer, int position, double time)
            {
                _capture = capture;
                _buffer = buffer;
                _position = position;
                _time = time;
            }

            public override AudioClip ExtractUntilNow()
            {
                return _capture.ExtractSince(_buffer, _position, _time);
            }

            public override void WhenMarked(Action onMarked)
            {
                onMarked();
            }
        }
    }
}
