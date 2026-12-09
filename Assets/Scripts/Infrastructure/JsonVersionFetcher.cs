using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.ValueObjects;
using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using UnityEngine.Networking;

namespace Assets.Scripts.Infrastructure
{
    public sealed class JsonVersionFetcher
    {
        /// <summary>
        /// 応答を待つ上限（秒）。確認は待たずに走らせているため、電波の弱い場所で待ち続けると
        /// 遅れて届いた結果でレッスンの途中に更新案内が出てしまう。届かなければ早めに諦める。
        /// </summary>
        private const int TimeoutSeconds = 10;

        private readonly string _jsonUrl;

        public JsonVersionFetcher(string jsonUrl)
        {
            _jsonUrl = jsonUrl;
        }

        public async UniTask<VersionCheckResult> FetchLatestAsync()
        {
            using var request = UnityWebRequest.Get(_jsonUrl);
            request.timeout = TimeoutSeconds;
            try
            {
                // 通信の失敗・タイムアウト・エラー応答（404 など）は UniTask が例外にするため、下の catch で扱う。
                await request.SendWebRequest();

                var data = JsonUtility.FromJson<VersionJson>(request.downloadHandler.text);

                // 該当ストアのバージョンが JSON に無い（未設定）ときは判定できない。
                if (!AppVersion.TryCreate(data.StoreVersion(), out var storeVersion))
                {
                    Debug.LogWarning($"[VersionCheck] JSON のバージョンが未設定または不正: '{data.StoreVersion()}'");
                    return VersionCheckResult.FetchFailed;
                }

                var currentVersion = CurrentAppVersion.Value;
                Debug.Log($"[VersionCheck] ストア {storeVersion} / 自分 {currentVersion}");

                if (storeVersion.IsNewerThan(currentVersion))
                {
                    return VersionCheckResult.UpdateAvailable(storeVersion, data.DownloadUrl());
                }

                return VersionCheckResult.UpToDate;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VersionCheck] 取得失敗: {_jsonUrl} ({ex.Message})");
                return VersionCheckResult.FetchFailed;
            }
        }

        /// <summary>
        /// 先生用（Mac / Windows）と生徒用（iPhone / Android）はストア上で別プロダクトのため、
        /// それぞれのバージョンと配布URLを持つ。student～ が生徒用。
        /// 起動中のビルドと実行OSに対応する値だけを使う。
        /// </summary>
        [Serializable]
        private class VersionJson
        {
            public string versionMac;
            public string versionWindows;
            public string downloadUrlMac;
            public string downloadUrlWindows;
            public string studentVersioniPhone;
            public string studentVersionAndroid;
            public string studentDownloadUrliPhone;
            public string studentDownloadUrlAndroid;

            private static bool IsMac => Application.platform == RuntimePlatform.OSXPlayer;

            private static bool IsIPhone => Application.platform == RuntimePlatform.IPhonePlayer;

            public string StoreVersion()
            {
                if (AppMode.IsTeacher)
                {
                    return IsMac ? versionMac : versionWindows;
                }
                return IsIPhone ? studentVersioniPhone : studentVersionAndroid;
            }

            public string DownloadUrl()
            {
                if (AppMode.IsTeacher)
                {
                    return IsMac ? downloadUrlMac : downloadUrlWindows;
                }
                return IsIPhone ? studentDownloadUrliPhone : studentDownloadUrlAndroid;
            }
        }
    }
}
