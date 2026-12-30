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
            // 保存値は音源セットを減らしたアップデート後に範囲外になり得るため、必ず一覧の範囲へ丸める。
            CurrentIndex = Mathf.Clamp(SoundSourcePreference.Recall(0), 0, _soundSets.Count - 1);
            ApplySoundSet(_soundSets[CurrentIndex]);
        }

        /// <summary>
        /// 指定インデックスの音源セットに切り替える。
        /// </summary>
        public void SwitchTo(int index)
        {
            CurrentIndex = index;
            SoundSourcePreference.Remember(index);
            ApplySoundSet(_soundSets[index]);
            _onChanged.OnNext(index);
        }

        private void ApplySoundSet(PianoSoundSet soundSet)
        {
            PianoController.Instance.ApplySoundSet(soundSet);
        }
    }
}
