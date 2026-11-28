using Assets.Scripts.Domain.StaticValues;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using Assets.Scripts.UI.MelodyUI;
using Assets.Scripts.UI.Piano;
using R3;
using System.Collections;
using UnityEngine;

namespace Assets.Scripts.UI
{
    public sealed class PhraseRecorder : MonoBehaviour
    {
        public static PhraseRecorder Instance { get; private set; }

        [SerializeField] private AudioSource _playbackSource;

        private MicrophoneCapture _capture = new(null);
        private CaptureStart _phraseStart;
        private readonly ReactiveProperty<RecordedPhrase> _recordedPhrase = new(null);

        public string[] AvailableDevices => Microphone.devices;

        private readonly ReactiveProperty<RecordingState> _state = new(RecordingState.Disabled);
        public Observable<RecordingState> State => _state;

        /// <summary>
        /// 再生できるか。録音済みのフレーズがあり、状態が聞き返しを許すとき。
        /// </summary>
        public Observable<bool> CanPlay =>
            _recordedPhrase.CombineLatest(_state, (phrase, state) =>
                phrase != null && state.CanReplay);

        private readonly Subject<Unit> _onMicAccessFailed = new();
        public Observable<Unit> OnMicAccessFailed => _onMicAccessFailed;

        private readonly ReactiveProperty<bool> _isPlaybackActive = new(false);
        public Observable<bool> IsPlaybackActive => _isPlaybackActive;

        private Coroutine _playbackRoutine;

        public void SelectDevice(string deviceName)
        {
            if (_capture.IsSameDevice(deviceName))
            {
                return;
            }
            // 開きっぱなしのマイクは切り替え前のデバイスを掴んでいるため、閉じて録音から降ろす
            _capture.Close();
            _capture = new MicrophoneCapture(deviceName);
            _state.Value = RecordingState.Disabled;
        }

        public void ToggleRecording()
        {
            _state.Value = _state.Value.Toggle(openMic: OpenMic, closeMic: _capture.Close);
        }

        private bool OpenMic()
        {
            if (_capture.Open())
            {
                return true;
            }
            _onMicAccessFailed.OnNext(Unit.Default);
            return false;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            MelodyPlayer.Instance.OnMelodyBegan
                .Subscribe(_ => StartPhrase())
                .AddTo(this);

            MelodyPlayer.Instance.OnMelodyEnded
                .Subscribe(phrase => EndPhrase(phrase))
                .AddTo(this);

            MelodyPlayer.Instance.OnPlayEnded
                .Subscribe(_ => EndSession())
                .AddTo(this);
        }

        /// <summary>
        /// 1フレーズの録音を始める。自動転調では周ごとに呼ばれ、そのたびに録り直しになる。
        /// </summary>
        private void StartPhrase()
        {
            _state.Value = _state.Value.BeginPhrase(onBegin: () => _phraseStart = _capture.MarkStart());
        }

        /// <summary>
        /// 1フレーズを弾き終えた。Bluetooth スピーカーの遅れで後ろにずれる歌い終わりまで待ってから切り出す。
        /// 起点はここで確定させて渡すため、待っている間に次のフレーズが始まっても影響しない。
        /// </summary>
        private void EndPhrase(PlayedPhrase phrase)
        {
            _state.Value.EndPhrase(onCapture: () => StartCoroutine(CaptureAfterTail(_phraseStart, phrase)));
        }

        // 切り出せなかったときは録音済みの中身を触らない（直前のフレーズを残す）。
        // テンポは録音した時点のものを持ち帰る。あとで変えられても鍵盤の動きが声からずれない。
        private IEnumerator CaptureAfterTail(CaptureStart start, PlayedPhrase phrase)
        {
            yield return new WaitForSeconds(RecordingRules.CaptureTailSec);

            var clip = start.ExtractUntilNow();
            if (clip == null)
            {
                yield break;
            }
            _recordedPhrase.Value = new RecordedPhrase(clip, phrase, BPMManager.Instance.Current);
        }

        /// <summary>
        /// 再生が終わった。録音はすぐ待機に戻す。
        /// 最後のフレーズは歌い終わりを待ってから切り出すため、その間（CaptureTailSec）は
        /// 表示が待機でも裏では声を拾っている。短い間なので表示はそろえない。
        /// </summary>
        private void EndSession()
        {
            _state.Value = _state.Value.EndSession();
        }

        public void Play()
        {
            var phrase = _recordedPhrase.Value;
            if (phrase == null)
            {
                return;
            }

            StopPlayback();
            _isPlaybackActive.Value = true;
            _playbackRoutine = StartCoroutine(PlayPhrase(phrase));
        }

        // 録音は MelodyPlayer を通さず自前で鳴らす。通すと転調ループ・権限の受け渡し・
        // 生徒への送信まで動いてしまい、さらに OnMelodyBegan で録音が録り直しになる。
        private IEnumerator PlayPhrase(RecordedPhrase phrase)
        {
            var piano = PianoController.Instance;
            piano.StopAllKeys(true);

            yield return phrase.Replay(piano, _playbackSource);

            _isPlaybackActive.Value = false;
            _playbackRoutine = null;
        }

        // 鳴っている途中でもう一度押されたときのために、伴奏と声の両方を降ろす。
        // コルーチンを止めるだけでは、先に鳴らし始めた声が残って二重に重なる。
        private void StopPlayback()
        {
            if (_playbackRoutine != null)
            {
                StopCoroutine(_playbackRoutine);
                _playbackRoutine = null;
            }
            _playbackSource.Stop();
        }

        private void OnDestroy()
        {
            _capture.Close();
            _recordedPhrase.Dispose();
            _state.Dispose();
            _isPlaybackActive.Dispose();
            _onMicAccessFailed.Dispose();
        }
    }
}
