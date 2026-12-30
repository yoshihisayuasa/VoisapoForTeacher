using UnityEngine;
using Cysharp.Threading.Tasks;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// 音源再生（インフラ層）
    /// </summary>
    public class PianoKeyInfrastructure
    {
        private readonly AudioSource _audioSource;
        private System.Threading.CancellationTokenSource _fadeOutCts;

        public PianoKeyInfrastructure(AudioSource audioSource)
        {
            _audioSource = audioSource;
        }

        public void SwapClip(AudioClip newClip)
        {
            _audioSource.clip = newClip;
        }

        public void PlaySound(float volume)
        {
            // 新しい音の再生時はフェードアウトをキャンセル
            if(_fadeOutCts != null)
            {
                _fadeOutCts.Cancel();
                _fadeOutCts.Dispose();
                _fadeOutCts = null;

            }
            _audioSource.volume = volume;
            _audioSource.Play();
        }

        public void StopSound(float fadeOutDuration)
        {
            // すでにフェード中か、鳴っていない。相手側で音を鳴らしている間は、鳴らしていない鍵盤にも呼ばれる。
            if (_fadeOutCts != null || !_audioSource.isPlaying)
            {
                return;
            }

            // フェードの途中で画面を離れると AudioSource が破棄される。
            // 破棄されたらフェードも止め、破棄後の AudioSource に触らないようにする。
            _fadeOutCts = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(
                _audioSource.GetCancellationTokenOnDestroy());
            FadeOutAndStopAsync(fadeOutDuration, _fadeOutCts.Token).Forget();
        }

        private async UniTaskVoid FadeOutAndStopAsync(float duration, System.Threading.CancellationToken token)
        {
            float startVolume = _audioSource.volume;
            float time = 0.0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                _audioSource.volume = Mathf.Lerp(startVolume, 0f, Mathf.SmoothStep(0f, 1f, time / duration));
                await UniTask.Yield(PlayerLoopTiming.Update, token);//次のフレームまで待機
            }

            _audioSource.Stop();
            _fadeOutCts.Dispose();
            _fadeOutCts = null;

        }
    }
}