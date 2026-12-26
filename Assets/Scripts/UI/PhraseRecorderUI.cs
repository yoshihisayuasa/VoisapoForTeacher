using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using Assets.Scripts.UI.Modal;
using R3;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// Record &amp; Play の操作部。録音ボタンは3通りに見せる。
    /// ・無効 = 白
    /// ・有効でメロディの外（待機）= 暗い赤の点灯
    /// ・フレーズを録っている間 = 赤⇄暗い赤の点滅
    /// 録音が有効でもメロディの外では録っていないことが、見た目で分かるようにする。
    /// </summary>
    public sealed class PhraseRecorderUI : MonoBehaviour
    {
        private static readonly Color CapturingColor = AppColors.TeacherSide;
        private static readonly Color ArmedColor = new(0.55f, 0.15f, 0.15f);
        private static readonly Color DisabledColor = Color.white;
        private const float BlinkIntervalSec = 0.5f;

        private static readonly LocalizedMessage MicAccessFailedBody = new(
            japanese: "マイクを使えません。マイクの接続と、OSのプライバシー設定を確認してください。",
            english: "The microphone is unavailable. Please check its connection and your OS privacy settings.");

        [SerializeField] private Button _playButton;

        [SerializeField]
        [Tooltip("聞き返しでメロディを止めるとき、停止を生徒へ送るPhotonゲートウェイ")]
        private PianoNetworkGateway _network;

        [SerializeField] private Button _recordToggleButton;
        [SerializeField] private GameObject _disabledGuide;
        [SerializeField, FormerlySerializedAs("_standbyGuide")] private GameObject _enabledGuide;

        private Coroutine _blinkCoroutine;
        private MelodyStopper _stopper;

        private void Awake()
        {
            _stopper = new MelodyStopper(_network);
        }

        private void Start()
        {
            PhraseRecorder.Instance.CanPlay
                .Subscribe(canPlay => _playButton.interactable = canPlay)
                .AddTo(this);

            Observable.CombineLatest(
                    PhraseRecorder.Instance.State,
                    PhraseRecorder.Instance.IsCapturing,
                    (state, isCapturing) => (state, isCapturing))
                .Subscribe(x => ApplyState(x.state, x.isCapturing))
                .AddTo(this);

            PhraseRecorder.Instance.IsPlaybackActive
                .Subscribe(isPlaying => _playButton.image.color = AppColors.ActiveOrWhite(isPlaying))
                .AddTo(this);

            PhraseRecorder.Instance.OnMicAccessFailed
                .Subscribe(_ => OnMicAccessFailed())
                .AddTo(this);

            _playButton.onClick.AddListener(OnPlayButtonClicked);
            _recordToggleButton.onClick.AddListener(OnRecordToggleClicked);
        }

        // 録音を止めた直後は、無効でも歌い終わりを待って録っていることがある。無効なら白を優先する。
        private void ApplyState(RecordingState state, bool isCapturing)
        {
            StopBlink();
            state.Describe(
                onDisabled: ShowDisabled,
                onEnabled: () => ShowEnabled(isCapturing));
        }

        private void ShowDisabled()
        {
            _disabledGuide.SetActive(true);
            _enabledGuide.SetActive(false);
            _recordToggleButton.image.color = DisabledColor;
        }

        private void ShowEnabled(bool isCapturing)
        {
            _disabledGuide.SetActive(false);
            _enabledGuide.SetActive(true);
            if (isCapturing)
            {
                _blinkCoroutine = StartCoroutine(Blink());
                return;
            }
            _recordToggleButton.image.color = ArmedColor;
        }

        private IEnumerator Blink()
        {
            var wait = new WaitForSeconds(BlinkIntervalSec);
            while (true)
            {
                _recordToggleButton.image.color = CapturingColor;
                yield return wait;
                _recordToggleButton.image.color = ArmedColor;
                yield return wait;
            }
        }

        private void StopBlink()
        {
            if (_blinkCoroutine == null)
            {
                return;
            }
            StopCoroutine(_blinkCoroutine);
            _blinkCoroutine = null;
        }

        // メロディの再生中に押されたら、停止ボタンと同じ止め方で止めてから聞き返す。
        // 鍵盤を押すと聞き返しが止まるのと対になり、後から押した操作が勝つ。
        // 先に止めることで、録っている途中のフレーズが止めたところまで切り出される。
        private void OnPlayButtonClicked()
        {
            _stopper.Stop();
            PhraseRecorder.Instance.Play();
        }

        private void OnRecordToggleClicked()
        {
            PhraseRecorder.Instance.ToggleRecording();
        }

        private void OnMicAccessFailed()
        {
            ConfirmModalUI.Show(MicAccessFailedBody.ForCurrentLanguage());
        }
    }
}
