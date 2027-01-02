using Assets.Scripts.Domain.StaticValues;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using Assets.Scripts.UI.MelodyUI;
using R3;
using System.Collections;
using UnityEngine;

namespace Assets.Scripts.UI
{
    public sealed class PhraseRecorder : MonoBehaviour
    {
        public static PhraseRecorder Instance { get; private set; }

        [SerializeField] private AudioSource _playbackSource;

        private IMicrophonePermission _micPermission;
        private IMicrophoneList _micList;
        private MicrophoneCapture _capture;

        // 弾き途中のフレーズの起点（そのとき弾いているフレーズも一緒に持つ）。
        // 弾き終わり（途中で止めたときも含む）か録音の停止で取り出し、再生終了かマイクの切り替えで捨てる。
        // 弾き途中でなければ None。
        private CaptureStart _phraseStart = CaptureStart.None;
        private readonly ReactiveProperty<RecordedPhrase> _recordedPhrase = new(null);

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

        private PhrasePlayback _playback;

        /// <summary>聞き返している最中か（片付くのを待っている間も含む）。</summary>
        public Observable<bool> IsPlaybackActive => _playback.IsActive;

        /// <summary>devices の中で、今使っているマイクが何番目か。既定のマイクなら -1。</summary>
        public int IndexOfDeviceIn(string[] devices)
        {
            return _capture.IndexIn(devices);
        }

        /// <summary>
        /// 録音に使うマイクを選ぶ。null なら既定のマイク（OS で既定にしているマイク）。
        /// 録音が有効なら、選んだマイクを開いてそのまま続ける。開けなければ録音は無効になる。
        /// このコンポーネントは画面を移るたびに作り直されるため、選んだマイクは端末に覚えさせる。
        /// </summary>
        public void SelectDevice(string deviceName)
        {
            RecordingDevicePreference.Remember(deviceName);
            if (_capture.IsSameDevice(deviceName))
            {
                return;
            }
            SwitchDevice(deviceName);
        }

        /// <summary>
        /// マイクの一覧を、今つながっているマイクに合わせる。一覧を見せる前に呼ぶ。
        /// 合わせると開いていたマイクが使えなくなるため、録音が有効なら、選んであるマイクを開き直して続ける。
        /// </summary>
        public void RefreshDevices()
        {
            if (_micList.Refresh())
            {
                SwitchDevice(RecordingDevicePreference.Recall());
            }
        }

        private void SwitchDevice(string deviceName)
        {
            // 開きっぱなしのマイクは切り替え前のデバイスを掴んでいるため、閉じて差し替える。
            // 前のマイクのバッファはもう使わないので破棄する。弾き途中や、歌い終わりを待っているフレーズは捨てられるが、
            // マイクの切り替えは弾いている最中には行わないので問題ない。
            DiscardPhrase();
            ReplaceCapture(deviceName);
            _state.Value = _state.Value.ChangeMic(openMic: OpenCapture);
        }

        private void ReplaceCapture(string deviceName)
        {
            _capture.Release();
            _capture = new MicrophoneCapture(deviceName, _micPermission, _micList);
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

        // 使うマイクは開くたびに決め直す。選んだマイクが抜かれていれば、既定のマイクで録る。
        // 抜かれたマイクの名前を持ち続けると開けず、設定画面には「既定のマイク」と出るため選び直すこともできない。
        // 一覧が古いと抜かれたマイクを選んでしまうため、先に合わせる。
        private bool OpenMic()
        {
            _micList.Refresh();
            ReplaceCapture(RecordingDevicePreference.Recall());
            return OpenCapture();
        }

        private bool OpenCapture()
        {
            if (_capture.Open())
            {
                StartCoroutine(ReopenAfterPermissionAnswered());
                return true;
            }
            _onMicAccessFailed.OnNext(Unit.Default);
            return false;
        }

        // 初めてマイクを開くと、OS が使用の許可を尋ねる（macOS）。答える前に開いたマイクは無音のままのことがあるため、
        // 答えを待って開き直す。拒否されたなら開けないので、録音は無効に戻り、案内が出る。
        // 待っている間に録音が無効にされていれば、ChangeMic は何もしない。
        private IEnumerator ReopenAfterPermissionAnswered()
        {
            if (!_capture.IsAwaitingPermission)
            {
                yield break;
            }
            yield return new WaitWhile(() => _capture.IsAwaitingPermission);
            _state.Value = _state.Value.ChangeMic(openMic: OpenMic);
        }

        private void Awake()
        {
            _playback = new PhrasePlayback(this, _playbackSource, _recordedPhrase, _capturingCount);
            _micPermission = MicrophonePermissionFactory.Create();
            _micList = MicrophoneListFactory.Create();
            _capture = new MicrophoneCapture(RecordingDevicePreference.Recall(), _micPermission, _micList);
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
            // 次へ進む合図として聞き返しを降ろす。残すと前の声がメロディと重なり、
            // 録音が有効なら、スピーカーから流れる前の声がマイクに入って次のフレーズに混ざる。
            // 再生中になるのは和音パートより前なので、メロディの録音が始まる前に止まる。
            MelodyPlayer.Instance.IsPlaying
                .Where(isPlaying => isPlaying)
                .Subscribe(_ => _playback.Stop())
                .AddTo(this);
        }

        /// <summary>
        /// 1フレーズの録音を始める。自動転調では周ごとに呼ばれ、そのたびに録り直しになる。
        /// </summary>
        private void StartPhrase(PlayedPhrase phrase)
        {
            _state.Value = _state.Value.BeginPhrase(
                ensureMic: EnsureMic,
                onBegin: () =>
                {
                    // 前の起点は、弾き終わりか再生終了で必ず取り出し済み。
                    _phraseStart = _capture.MarkStart(phrase);
                    _capturingCount.Value++;
                });
        }

        // 録音を有効にしたままマイクが抜かれると、録れていないのに録っている表示になる。
        // 抜き差しがあれば開き直し、選んだマイクが抜かれたままなら既定のマイクで続ける。
        private bool EnsureMic()
        {
            return _capture.CanKeepRecording() || OpenMic();
        }

        // 弾き途中の起点を、切り出さずに捨てる。中断で弾き終わりが来なかったフレーズと、マイクを切り替えたときのため。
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
        // 録っている数は起点を取った時点で数えてあり、ここでは減らすだけ。
        // 録音済みのフレーズを差し替えてから減らす。先に減らすと、一瞬だけ前のフレーズで押せる状態になる。
        private IEnumerator CaptureAfterTail(CaptureStart start)
        {
            yield return new WaitForSeconds(RecordingRules.CaptureTailSec);

            start.ExtractUntilNow((voice, phrase) => ReplaceRecordedPhrase(new RecordedPhrase(voice, phrase)));
            _capturingCount.Value--;
        }

        // 差し替えてから前のフレーズを破棄する（購読側が破棄済みのクリップを見ないように）。
        // 聞き返しは録っている数が 0 になってから鳴らし、鍵盤が押されれば先に止まるため、
        // 鳴っている最中のフレーズがここで破棄されることはない。
        private void ReplaceRecordedPhrase(RecordedPhrase next)
        {
            var previous = _recordedPhrase.Value;
            _recordedPhrase.Value = next;
            previous?.Discard();
        }

        /// <summary>
        /// 最新のフレーズを聞き返す。呼べるのは CanPlay が true のときだけ。メロディは呼ぶ前に止めておく。
        /// </summary>
        public void Play()
        {
            _playback.Play();
        }

        /// <summary>聞き返しを止める。聞き返していなければ何も起きない。</summary>
        public void StopPlayback()
        {
            _playback.Stop();
        }

        private void OnDestroy()
        {
            _capture.Release();
            _recordedPhrase.Value?.Discard();
            _recordedPhrase.Dispose();
            _state.Dispose();
            _capturingCount.Dispose();
            _playback.Dispose();
            _onMicAccessFailed.Dispose();
        }
    }
}
