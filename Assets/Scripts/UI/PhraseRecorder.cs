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

        // 弾き途中のフレーズの起点（そのとき弾いているフレーズも一緒に持つ）。
        // 弾き終わり（途中で止めたときも含む）か録音の停止で取り出し、再生終了で捨てる。
        // 弾き途中でなければ None。
        private CaptureStart _phraseStart = CaptureStart.None;
        private readonly ReactiveProperty<RecordedPhrase> _recordedPhrase = new(null);

        public string[] AvailableDevices => Microphone.devices;

        private readonly ReactiveProperty<RecordingState> _state = new(RecordingState.Disabled);
        public Observable<RecordingState> State => _state;

        // 録っている途中か、歌い終わりを待って切り出しを控えているフレーズの数。
        // 起点を取ったときに増やし、切り出し終えたとき（または起点を捨てたとき）に減らす。
        // 待ちは重なる。自動転調で和音パートが 0.5 秒より短いとき（1拍の和音で BPM 120 超）は、
        // 前の周の待ちが終わる前に次の周を録り始める。Single を 0.5 秒以内に押し直したときも同じ。
        // 有無（bool）で持つと、先の待ちが終わった時点で「録っていない」になり、
        // 次の周を録っている途中に点滅が止まったり、聞き返しが後の待ちを待たずに前のフレーズを鳴らしてしまう。
        private readonly ReactiveProperty<int> _capturingCount = new(0);

        /// <summary>
        /// 今フレーズを録っているか（歌い終わりを待っている間も含む）。録音が有効でも、メロディの外では録っていない。
        /// </summary>
        public Observable<bool> IsCapturing =>
            _capturingCount.Select(count => count > 0).DistinctUntilChanged();

        /// <summary>
        /// 聞き返せるか。録音済みのフレーズがあるか、いまフレーズを録っているとき。
        /// メロディの再生中でも押せる（押した側がメロディを止めてから Play を呼ぶ）。
        /// 録っている途中なら、Play がそのフレーズの切り出しを待ってから鳴らす。
        /// </summary>
        public Observable<bool> CanPlay =>
            Observable.CombineLatest(
                _recordedPhrase,
                _capturingCount,
                (phrase, capturingCount) => phrase != null || capturingCount > 0);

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
            CloseMic();
            _capture = new MicrophoneCapture(deviceName);
            _state.Value = RecordingState.Disabled;
        }

        public void ToggleRecording()
        {
            _state.Value = _state.Value.Toggle(openMic: OpenMic, closeMic: CloseMic);
        }

        // 弾き途中で止めても、止めた時点までを1フレーズとして残す。
        // マイクは閉じた時点までを切り出せるので、歌い終わりを待つ流れは弾き終わりと同じでよい。
        private void CloseMic()
        {
            EndPhrase();
            _capture.Close();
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
                .Subscribe(phrase => StartPhrase(phrase))
                .AddTo(this);

            MelodyPlayer.Instance.OnMelodyEnded
                .Subscribe(_ => EndPhrase())
                .AddTo(this);

            MelodyPlayer.Instance.OnPlayEnded
                .Subscribe(_ => DiscardPhrase())
                .AddTo(this);

            // 聞き返しの途中で鍵盤が押されたら（バトンの引き継ぎなどクリック以外の始まり方も含む）、
            // 次へ進む合図として聞き返しを降ろす。残すと鍵盤の動きがメロディと重なり、
            // 録音が有効なら、スピーカーから流れる前の声がマイクに入って次のフレーズに混ざる。
            // 再生中になるのは和音パートより前なので、メロディの録音が始まる前に止まる。
            MelodyPlayer.Instance.IsPlaying
                .Where(isPlaying => isPlaying)
                .Subscribe(_ => StopPlayback())
                .AddTo(this);
        }

        /// <summary>
        /// 1フレーズの録音を始める。自動転調では周ごとに呼ばれ、そのたびに録り直しになる。
        /// </summary>
        private void StartPhrase(PlayedPhrase phrase)
        {
            _state.Value.BeginPhrase(onBegin: () =>
            {
                // 前の起点はふつう弾き終わりか再生終了で取り出し済み。ただしバトンの引き継ぎ
                // （MelodyPlayer.PromotePendingBatonIfAny）は再生終了を通らずにメロディを始め直すため、
                // Single の弾き途中に届くと前の起点が残っている。捨てずに上書きすると録っている数が戻らず、
                // 再生ボタンが押せないままになる。
                DiscardPhrase();
                _phraseStart = _capture.MarkStart(phrase);
                _capturingCount.Value++;
            });
        }

        // 弾き途中の起点を、切り出さずに捨てる。中断で弾き終わりが来なかったフレーズのため。
        private void DiscardPhrase()
        {
            _phraseStart.WhenMarked(() => _capturingCount.Value--);
            _phraseStart = CaptureStart.None;
        }

        /// <summary>
        /// 1フレーズを弾き終えた。メロディの途中で再生や録音を止めたときもここに来て、弾けたところまでを切り出す。
        /// 和音パートで止めたときは、前の周の弾き終わりで起点を取り出し済みなので何も切り出さず、
        /// 前の録音が残る（止めるのが遅れて次の周に入っただけのことが多い）。
        ///
        /// Bluetooth スピーカーの遅れで後ろにずれる歌い終わりまで待ってから切り出す。
        /// 起点はここで取り出して渡すため、待っている間に次のフレーズが始まっても影響しない。
        /// </summary>
        private void EndPhrase()
        {
            var start = _phraseStart;
            _phraseStart = CaptureStart.None;
            start.WhenMarked(() => StartCoroutine(CaptureAfterTail(start)));
        }

        // 切り出せなかったときは録音済みの中身を触らない（直前のフレーズを残す）。
        // テンポは録音した時点のものを持ち帰る。あとで変えられても鍵盤の動きが声からずれない。
        // 録っている数は起点を取った時点で数えてあり、ここでは減らすだけ。
        // 録音済みのフレーズを差し替えてから減らす。先に減らすと、一瞬だけ前のフレーズで押せる状態になる。
        private IEnumerator CaptureAfterTail(CaptureStart start)
        {
            yield return new WaitForSeconds(RecordingRules.CaptureTailSec);

            start.ExtractUntilNow((clip, phrase) =>
                _recordedPhrase.Value = new RecordedPhrase(clip, phrase, BPMManager.Instance.Current));
            _capturingCount.Value--;
        }

        /// <summary>
        /// 最新のフレーズを聞き返す。呼べるのは CanPlay が true のときだけ。メロディは呼ぶ前に止めておく。
        /// 録っている途中や切り出し待ちのフレーズがあれば、片付いて最新に差し替わってから鳴らす。
        /// 待っている間も再生中として表示する。
        /// </summary>
        public void Play()
        {
            StopPlayback();
            _isPlaybackActive.Value = true;
            _playbackRoutine = StartCoroutine(PlayPhrase());
        }

        // 録音は MelodyPlayer を通さず自前で鳴らす。通すと転調ループ・権限の受け渡し・
        // 生徒への送信まで動いてしまい、さらに OnMelodyBegan で録音が録り直しになる。
        private IEnumerator PlayPhrase()
        {
            yield return new WaitUntil(() => _capturingCount.Value == 0);

            // 初めてのフレーズを切り出せなかったとき（録音が短すぎた、マイクを開き直した）は、
            // 待ち終わっても録音済みが無い。押せた時点では録っていたので、ここで初めて分かる。
            var phrase = _recordedPhrase.Value;
            if (phrase == null)
            {
                _isPlaybackActive.Value = false;
                _playbackRoutine = null;
                yield break;
            }

            var piano = PianoController.Instance;
            piano.StopAllKeys(true);

            yield return phrase.Replay(piano, _playbackSource);

            _isPlaybackActive.Value = false;
            _playbackRoutine = null;
        }

        // 鳴っている途中でもう一度押されたときや、メロディの再生が始まったときのために、
        // 鍵盤の動きと声の両方を降ろす。コルーチンを止めるだけでは、先に鳴らし始めた声が残って二重に重なる。
        // コルーチンを止めると PlayPhrase の末尾を通らないため、再生中の表示もここで戻す。
        private void StopPlayback()
        {
            if (_playbackRoutine != null)
            {
                StopCoroutine(_playbackRoutine);
                _playbackRoutine = null;
            }
            _playbackSource.Stop();
            _isPlaybackActive.Value = false;
        }

        private void OnDestroy()
        {
            _capture.Close();
            _recordedPhrase.Dispose();
            _state.Dispose();
            _capturingCount.Dispose();
            _isPlaybackActive.Dispose();
            _onMicAccessFailed.Dispose();
        }
    }
}
