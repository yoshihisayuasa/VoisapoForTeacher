using Assets.Scripts.UI.Piano;
using R3;
using System;
using System.Collections;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 録音したフレーズの聞き返し。録音（PhraseRecorder）から、最新のフレーズと録っている数だけを受け取る。
    ///
    /// 録音は MelodyPlayer を通さず自前で鳴らす。通すと転調ループ・権限の受け渡し・
    /// 生徒への送信まで動いてしまい、さらに OnMelodyBegan で録音が録り直しになる。
    ///
    /// コルーチンは MonoBehaviour でしか回せないため、持ち主（host）に回してもらう。
    /// </summary>
    public sealed class PhrasePlayback : IDisposable
    {
        private readonly MonoBehaviour _host;
        private readonly AudioSource _source;
        private readonly ReadOnlyReactiveProperty<RecordedPhrase> _latestPhrase;
        private readonly ReadOnlyReactiveProperty<int> _capturingCount;

        private readonly ReactiveProperty<bool> _isActive = new(false);
        private Coroutine _routine;

        public PhrasePlayback(
            MonoBehaviour host,
            AudioSource source,
            ReadOnlyReactiveProperty<RecordedPhrase> latestPhrase,
            ReadOnlyReactiveProperty<int> capturingCount)
        {
            _host = host;
            _source = source;
            _latestPhrase = latestPhrase;
            _capturingCount = capturingCount;
        }

        /// <summary>聞き返している最中か（片付くのを待っている間も含む）。</summary>
        public Observable<bool> IsActive => _isActive;

        /// <summary>
        /// 最新のフレーズを聞き返す。メロディは呼ぶ前に止めておく。
        /// 録っている途中や切り出し待ちのフレーズがあれば、片付いて最新に差し替わってから鳴らす。
        /// </summary>
        public void Play()
        {
            Stop();
            _isActive.Value = true;
            _routine = _host.StartCoroutine(Run());
        }

        /// <summary>
        /// 聞き返しを降ろす。鍵盤の動きと声の両方を止める。コルーチンを止めるだけでは、
        /// 先に鳴らし始めた声が残って二重に重なる。コルーチンを止めると Run の末尾を通らないため、
        /// 聞き返し中の表示もここで戻す。
        /// </summary>
        public void Stop()
        {
            if (_routine != null)
            {
                _host.StopCoroutine(_routine);
                _routine = null;
            }
            _source.Stop();
            _isActive.Value = false;
        }

        private IEnumerator Run()
        {
            yield return new WaitUntil(() => _capturingCount.CurrentValue == 0);

            // 初めてのフレーズを切り出せなかったとき（録音が短すぎた、マイクを開き直した）は、
            // 待ち終わっても録音済みが無い。押せた時点では録っていたので、ここで初めて分かる。
            var phrase = _latestPhrase.CurrentValue;
            if (phrase != null)
            {
                var piano = PianoController.Instance;
                piano.StopAllKeys(true);
                yield return phrase.Replay(piano, _source);
            }

            _isActive.Value = false;
            _routine = null;
        }

        public void Dispose()
        {
            _isActive.Dispose();
        }
    }
}
