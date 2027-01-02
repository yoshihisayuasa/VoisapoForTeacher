using Assets.Scripts.Infrastructure;
using Assets.Scripts.UI.Piano;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 設定画面のうち、先生だけの欄（録音のマイク・ピアノの音源）。先生用の設定画面のプレハブにのみ付ける。
    /// </summary>
    public sealed class TeacherSettingsUI : MonoBehaviour
    {
        // マイクのドロップダウンの先頭は既定のマイク。一覧のマイクはその後ろに並ぶので、番号が1つずれる。
        private const int DefaultDeviceOption = 0;
        private static readonly LocalizedMessage DefaultDeviceLabel = new("既定のマイク", "Default Microphone");

        [SerializeField] private TMP_Dropdown _recordingDeviceDropdown;
        [SerializeField] private TMP_Dropdown _soundSourceDropdown;

        // ドロップダウンを作ったときのマイク一覧。選ばれた番号はこの一覧で引く
        // （開いている間にマイクを抜き差ししても、表示とずれないように）。
        private string[] _recordingDevices;

        private void Start()
        {
            InitializeRecordingDeviceDropdown();
            InitializeSoundSourceDropdown();
        }

        private void InitializeRecordingDeviceDropdown()
        {
            PhraseRecorder.Instance.RefreshDevices();
            _recordingDevices = MicrophoneCapture.AvailableDevices;

            var options = new List<string> { DefaultDeviceLabel.ForCurrentLanguage() };
            options.AddRange(_recordingDevices);
            _recordingDeviceDropdown.ClearOptions();
            _recordingDeviceDropdown.AddOptions(options);

            // 開いただけでは録音のマイクを変えない（変えると録っている途中のフレーズが捨てられる）。今使っているマイクを表示するだけ。
            // 既定のマイクは -1 なので、1 を足すと先頭の「既定のマイク」になる。
            _recordingDeviceDropdown.SetValueWithoutNotify(PhraseRecorder.Instance.IndexOfDeviceIn(_recordingDevices) + 1);
            _recordingDeviceDropdown.onValueChanged.AddListener(OnRecordingDeviceSelected);
        }

        private void InitializeSoundSourceDropdown()
        {
            _soundSourceDropdown.ClearOptions();
            _soundSourceDropdown.AddOptions(SoundSourceSwitcher.Instance.SoundSetNames);
            _soundSourceDropdown.SetValueWithoutNotify(SoundSourceSwitcher.Instance.CurrentIndex);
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
    }
}
