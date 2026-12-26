using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using Assets.Scripts.UI.Piano;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityScreenNavigator.Runtime.Core.Modal;

namespace Assets.Scripts.UI
{
    public sealed class SettingsUI : MonoBehaviour
    {
        [SerializeField] private TMP_Dropdown _recordingDeviceDropdown;
        [SerializeField] private TMP_Dropdown _soundSourceDropdown;
        [SerializeField] private Slider _pianoScaleSlider;
        [SerializeField] private Button _closeButton;

        private void Start()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            InitializeRecordingDeviceDropdown();
            InitializeSoundSourceDropdown();
            InitializePianoScaleSlider();
        }

        private void OnCloseButtonClicked()
        {
            ModalContainer.Of(transform).Pop(true);
        }

        // マイクのドロップダウンの先頭は既定のマイク。一覧のマイクはその後ろに並ぶので、番号が1つずれる。
        private const int DefaultDeviceOption = 0;
        private static readonly LocalizedMessage DefaultDeviceLabel = new("既定のマイク", "Default Microphone");

        // ドロップダウンを作ったときのマイク一覧。選ばれた番号はこの一覧で引く
        // （開いている間にマイクを抜き差ししても、表示とずれないように）。
        private string[] _recordingDevices;

        private void InitializeRecordingDeviceDropdown()
        {
            //生徒の場合はnull
            if (_recordingDeviceDropdown == null)
            {
                return;
            }
            _recordingDeviceDropdown.ClearOptions();

            _recordingDevices = MicrophoneCapture.AvailableDevices;
            _recordingDeviceDropdown.options.Add(new TMP_Dropdown.OptionData(DefaultDeviceLabel.ForCurrentLanguage()));
            foreach (var device in _recordingDevices)
            {
                _recordingDeviceDropdown.options.Add(new TMP_Dropdown.OptionData(device));
            }

            // 開いただけでは録音のマイクを変えない（変えると録っている途中のフレーズが捨てられる）。今使っているマイクを表示するだけ。
            // 既定のマイクは -1 なので、1 を足すと先頭の「既定のマイク」になる。
            _recordingDeviceDropdown.SetValueWithoutNotify(PhraseRecorder.Instance.IndexOfDeviceIn(_recordingDevices) + 1);
            _recordingDeviceDropdown.RefreshShownValue();
            _recordingDeviceDropdown.onValueChanged.AddListener(OnRecordingDeviceSelected);
        }

        private void InitializeSoundSourceDropdown()
        {
            if (_soundSourceDropdown == null)
            {
                return;
            }
            _soundSourceDropdown.ClearOptions();

            foreach (var name in SoundSourceSwitcher.Instance.SoundSetNames)
            {
                _soundSourceDropdown.options.Add(new TMP_Dropdown.OptionData(name));
            }

            _soundSourceDropdown.value = SoundSourceSwitcher.Instance.CurrentIndex;
            _soundSourceDropdown.RefreshShownValue();
            _soundSourceDropdown.onValueChanged.AddListener(OnSoundSourceSelected);
        }

        private void OnRecordingDeviceSelected(int option)
        {
            if (option == DefaultDeviceOption)
            {
                PhraseRecorder.Instance.SelectDevice(null);
                return;
            }
            PhraseRecorder.Instance.SelectDevice(_recordingDevices[option - 1]);
        }

        private void OnSoundSourceSelected(int index)
        {
            SoundSourceSwitcher.Instance.SwitchTo(index);
        }

        private void InitializePianoScaleSlider()
        {
            _pianoScaleSlider.minValue = PianoScale.Min;
            _pianoScaleSlider.maxValue = PianoScale.Max;
            _pianoScaleSlider.value = PianoScaleManager.Instance.Scale.Value;
            _pianoScaleSlider.onValueChanged.AddListener(PianoScaleManager.Instance.SetScale);
        }
    }
}