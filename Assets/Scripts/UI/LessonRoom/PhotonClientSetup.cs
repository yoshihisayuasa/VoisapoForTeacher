using Assets.Scripts.Infrastructure;
using ExitGames.Client.Photon;
using Photon.Pun;

namespace Assets.Scripts.UI.LessonRoom
{
    /// <summary>
    /// 先生と生徒に共通の、Photon への接続とその準備。
    /// </summary>
    public static class PhotonClientSetup
    {
        // Photon はこの値が同じアプリ同士しか同じルームに入れない。PUN に任せると PUN の版ごとに変わるため、
        // 配布済みの旧アプリ（PUN 2.40）が送る値に固定する。変えると旧アプリの相手がログインできず、
        // アプリが古いという警告も出せなくなる。
        private const string MatchmakingVersion = "_2.40";

        /// <summary>相手が確認できるよう自分のアプリバージョンを公開する。接続する前に呼ぶ。</summary>
        public static void Apply()
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable
            {
                { VersionObserver.VersionKey, CurrentAppVersion.Value.ToString() }
            });
        }

        /// <summary>サーバーに接続する。先生も生徒も、必ずここから接続する。</summary>
        public static void Connect()
        {
            // ConnectUsingSettings が PUN の版から作った値で上書きするので、必ずその後に設定する。
            // この値がサーバーに送られるのは通信がつながってからなので、ここで設定すれば間に合う。
            PhotonNetwork.ConnectUsingSettings();
            PhotonNetwork.NetworkingClient.AppVersion = MatchmakingVersion;
        }
    }
}
