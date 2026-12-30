using Assets.Scripts.Domain.ValueObjects;
using System;
using UnityEngine;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// 1フレーズの録音の起点と、そのとき弾き始めたフレーズ。起点ごとに値として持つので、
    /// 締めを待っている間に次のフレーズが起点を取り直しても、待っている側の起点は上書きされない。
    /// 弾き途中のフレーズがないときは None を持ち、切り出しても何も渡さない。
    /// </summary>
    public abstract class CaptureStart
    {
        /// <summary>弾き途中のフレーズがない。切り出しても何も渡さない。</summary>
        public static readonly CaptureStart None = new NoStart();

        private CaptureStart()
        {
        }

        /// <summary>
        /// 起点から現在までを切り出し、声と弾いていたフレーズを onExtracted に渡す。
        /// 切り出せなければ何もしない。
        /// </summary>
        public abstract void ExtractUntilNow(Action<CapturedVoice, PlayedPhrase> onExtracted);

        /// <summary>起点を取ってあれば onMarked を呼ぶ。None なら何もしない。</summary>
        public abstract void WhenMarked(Action onMarked);

        internal static CaptureStart At(MicrophoneCapture capture, AudioClip buffer, int position, double time, PlayedPhrase phrase)
        {
            return new MarkedStart(capture, buffer, position, time, phrase);
        }

        private sealed class NoStart : CaptureStart
        {
            public override void ExtractUntilNow(Action<CapturedVoice, PlayedPhrase> onExtracted)
            {
            }

            public override void WhenMarked(Action onMarked)
            {
            }
        }

        private sealed class MarkedStart : CaptureStart
        {
            private readonly MicrophoneCapture _capture;

            // 起点を取ったときの録音バッファ。マイクを開き直した・破棄したか（もう切り出せないか）を見分けるために持つ。
            private readonly AudioClip _buffer;
            private readonly int _position;
            private readonly double _time;
            private readonly PlayedPhrase _phrase;

            public MarkedStart(MicrophoneCapture capture, AudioClip buffer, int position, double time, PlayedPhrase phrase)
            {
                _capture = capture;
                _buffer = buffer;
                _position = position;
                _time = time;
                _phrase = phrase;
            }

            public override void ExtractUntilNow(Action<CapturedVoice, PlayedPhrase> onExtracted)
            {
                var voice = _capture.ExtractSince(_buffer, _position, _time);
                if (voice == null)
                {
                    return;
                }
                onExtracted(voice, _phrase);
            }

            public override void WhenMarked(Action onMarked)
            {
                onMarked();
            }
        }
    }
}
