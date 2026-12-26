using System;
using UnityEngine;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// 録音に使うマイクを端末に覚えさせる／思い出す。
    /// </summary>
    public static class RecordingDevicePreference
    {
        private const string PrefsKey = "RecordingDevice";

        /// <summary>選んだマイクを覚える。null なら既定のマイク。</summary>
        public static void Remember(string deviceName)
        {
            PlayerPrefs.SetString(PrefsKey, deviceName ?? string.Empty);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 覚えているマイクの名前を返す。まだ選んでいないときと、
        /// そのマイクが今つながっていないときは null（既定のマイク）。
        /// </summary>
        public static string Recall()
        {
            string saved = PlayerPrefs.GetString(PrefsKey, string.Empty);
            return Array.IndexOf(MicrophoneCapture.AvailableDevices, saved) >= 0 ? saved : null;
        }
    }
}
