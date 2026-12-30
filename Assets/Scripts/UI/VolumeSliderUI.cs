using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 音量スライダーUI制御
    /// </summary>
    public sealed class VolumeSliderUI : MonoBehaviour
    {
        [SerializeField] private Slider _slider;

        private void Start()
        {
            _slider.value = VolumeManager.Instance.Volume.Value;
            _slider.onValueChanged.AddListener(VolumeManager.Instance.SetVolume);
        }
    }
}