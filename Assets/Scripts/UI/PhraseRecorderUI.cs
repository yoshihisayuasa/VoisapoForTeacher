using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.UI.Modal;
using R3;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    public sealed class PhraseRecorderUI : MonoBehaviour
    {
        private static readonly Color EnabledColor = AppColors.TeacherSide;
        private static readonly Color DisabledColor = Color.white;

        private static readonly LocalizedMessage MicAccessFailedBody = new(
            japanese: "マイクへのアクセスが許可されていません。OSのプライバシー設定を確認してください。",
            english: "Microphone access is not allowed. Please check your OS privacy settings.");

        [SerializeField] private Button _playButton;
        [SerializeField] private Button _recordToggleButton;
        [SerializeField] private GameObject _disabledGuide;
        [SerializeField, FormerlySerializedAs("_standbyGuide")] private GameObject _enabledGuide;

        private void Start()
        {
            PhraseRecorder.Instance.CanPlay
                .Subscribe(canPlay => _playButton.interactable = canPlay)
                .AddTo(this);

            PhraseRecorder.Instance.State
                .Subscribe(state => state.Describe(onDisabled: ShowDisabled, onEnabled: ShowEnabled))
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

        private void ShowDisabled()
        {
            _disabledGuide.SetActive(true);
            _enabledGuide.SetActive(false);
            _recordToggleButton.image.color = DisabledColor;
        }

        private void ShowEnabled()
        {
            _disabledGuide.SetActive(false);
            _enabledGuide.SetActive(true);
            _recordToggleButton.image.color = EnabledColor;
        }

        private void OnPlayButtonClicked()
        {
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
