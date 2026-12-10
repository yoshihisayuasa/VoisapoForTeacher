using Assets.Scripts.Domain.ValueObjects;
using System;

namespace Assets.Scripts.Domain.Modules
{
    /// <summary>
    /// ストアの最新バージョンとの比較結果。
    /// 新しいバージョンがあるときだけ、そのバージョンと配布 URL を渡す。
    /// 最新のときと取得に失敗したときは何も渡さない（失敗の理由は取得する側がログに残す）。
    /// どちらになるかは結果の種類ごとのクラスが決める。
    /// </summary>
    public abstract class VersionCheckResult
    {
        /// <summary>通信の失敗や JSON の不備で比較できなかった。</summary>
        public static VersionCheckResult FetchFailed { get; } = new NoUpdateResult();

        /// <summary>動いているバージョンが最新だった。</summary>
        private static VersionCheckResult UpToDate { get; } = new NoUpdateResult();

        private VersionCheckResult()
        {
        }

        /// <summary>
        /// ストアのバージョンと動いているバージョンを比べる。
        /// ストアのほうが新しければ更新あり、そうでなければ最新とする。
        /// </summary>
        public static VersionCheckResult Compare(AppVersion storeVersion, AppVersion currentVersion, string downloadUrl)
        {
            if (storeVersion.IsNewerThan(currentVersion))
            {
                return new UpdateAvailableResult(storeVersion, downloadUrl);
            }
            return UpToDate;
        }

        /// <summary>新しいバージョンがあるときだけ、そのバージョンと配布 URL で onUpdateAvailable を呼ぶ。</summary>
        public abstract void IfUpdateAvailable(Action<AppVersion, string> onUpdateAvailable);

        private sealed class UpdateAvailableResult : VersionCheckResult
        {
            private readonly AppVersion _latest;
            private readonly string _downloadUrl;

            public UpdateAvailableResult(AppVersion latest, string downloadUrl)
            {
                _latest = latest;
                _downloadUrl = downloadUrl;
            }

            public override void IfUpdateAvailable(Action<AppVersion, string> onUpdateAvailable)
            {
                onUpdateAvailable(_latest, _downloadUrl);
            }
        }

        private sealed class NoUpdateResult : VersionCheckResult
        {
            public override void IfUpdateAvailable(Action<AppVersion, string> onUpdateAvailable)
            {
            }
        }
    }
}
