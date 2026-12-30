using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Infrastructure;
using R3;
using UnityEngine;

namespace Assets.Scripts.UI.Piano
{
    /// <summary>
    /// ピアノ音源セットの切り替えを管理するクラス。
    /// </summary>
    public sealed class SoundSourceSwitcher : MonoBehaviour
    {
        public static SoundSourceSwitcher Instance { get; private set; }

        [SerializeField]
        [Tooltip("切り替え可能な音源セット一覧")]
        private List<PianoSoundSet> _soundSets = new();

        public int CurrentIndex { get; private set; }

        private readonly Subject<int> _onChanged = new();
        public Observable<int> OnChanged => _onChanged;

        public float CurrentVolumeMultiplier => _soundSets[CurrentIndex].VolumeMultiplier;

        private void Awake()
        {
            Instance = this;
        }

        public List<string> SoundSetNames => _soundSets.Select(set => set.SetName).ToList();

        private void Start()
        {
            CurrentIndex = ClampToAvailable(SoundSourcePreference.Recall(0));
            PianoController.Instance.ApplySoundSet(_soundSets[CurrentIndex]);
        }

        /// <summary>
        /// 指定インデックスの音源セットに切り替える。
        /// </summary>
        public void SwitchTo(int index)
        {
            CurrentIndex = ClampToAvailable(index);
            SoundSourcePreference.Remember(CurrentIndex);
            PianoController.Instance.ApplySoundSet(_soundSets[CurrentIndex]);
            _onChanged.OnNext(CurrentIndex);
        }

        // 音源セットを減らしたアップデート後は、保存値や、古いアプリの先生から届く番号が範囲外になり得る。
        private int ClampToAvailable(int index)
        {
            return Mathf.Clamp(index, 0, _soundSets.Count - 1);
        }
    }
}
