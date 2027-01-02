#if ENABLE_WINMD_SUPPORT
using UnityEngine;
using Windows.Devices.Enumeration;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// UWP 用。Unity 6000.3.22f1 の Windows では、UWP でもエディタでも、マイクの一覧が起動したときのまま変わらず、音声システムを作り直すと更新される。
    /// 作り直すと鳴っている音が止まるため、Windows から抜き差しの通知を受け取っておき、あったときだけ作り直す。
    /// 画面を移る間の抜き差しも見逃さないよう、アプリの起動から終了まで1つだけを使い続ける。
    /// </summary>
    public sealed class UwpMicrophoneList : IMicrophoneList
    {
        public static readonly UwpMicrophoneList Instance = new();

        private readonly DeviceWatcher _watcher = DeviceInformation.CreateWatcher(DeviceClass.AudioCapture);

        // 通知は別のスレッドで届く。
        private volatile bool _isInitialListReported;
        private volatile bool _hasMissedChange;
        private volatile bool _hasMissedUnplug;

        public bool HasMissedChange => _hasMissedChange;

        public bool HasMissedUnplug => _hasMissedUnplug;

        private UwpMicrophoneList()
        {
            _watcher.Added += (_, _) => OnPlugged();
            _watcher.Removed += (_, _) => OnUnplugged();
            _watcher.EnumerationCompleted += (_, _) => _isInitialListReported = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartWatching()
        {
            Instance._watcher.Start();
        }

        // 始めに、つながっているマイクがすべて Added で届く。抜き差しではないので数えない。
        private void OnPlugged()
        {
            if (_isInitialListReported)
            {
                _hasMissedChange = true;
            }
        }

        private void OnUnplugged()
        {
            _hasMissedUnplug = true;
            _hasMissedChange = true;
        }

        public bool Refresh()
        {
            if (!_hasMissedChange)
            {
                return false;
            }
            // 作り直している間に届いた抜き差しを消さないよう、先に下ろす。
            _hasMissedChange = false;
            _hasMissedUnplug = false;
            AudioSettings.Reset(AudioSettings.GetConfiguration());
            return true;
        }
    }
}
#endif
