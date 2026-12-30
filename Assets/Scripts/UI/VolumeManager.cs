using Assets.Scripts.Domain.ValueObjects;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 音量管理クラス（シングルトン）。
    /// ディスクへの書き込み（PlayerPrefs.Save）は AppInitializer が一時停止時にまとめて行う。
    /// </summary>
    public class VolumeManager
    {
        private const string PrefsKey = "Volume";

        public static VolumeManager Instance { get; } = new VolumeManager();

        public Volume Volume { get; private set; }

        private VolumeManager()
        {
            Volume = new Volume(PlayerPrefs.GetFloat(PrefsKey, 1f));
        }

        public void SetVolume(float value)
        {
            Volume = new Volume(value);
            PlayerPrefs.SetFloat(PrefsKey, Volume.Value);
        }
    }
}
