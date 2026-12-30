using Assets.Scripts.Domain.ValueObjects;
using UnityEngine;
using UnityEngine.UI;
using UnityScreenNavigator.Runtime.Core.Modal;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 設定画面のうち、先生と生徒に共通の欄。先生だけの欄は <see cref="TeacherSettingsUI"/> が持つ。
    /// </summary>
    public sealed class SettingsUI : MonoBehaviour
    {
        [SerializeField] private Slider _pianoScaleSlider;
        [SerializeField] private Button _closeButton;

        private void Start()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            InitializePianoScaleSlider();
        }

        private void OnCloseButtonClicked()
        {
            ModalContainer.Of(transform).Pop(true);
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
