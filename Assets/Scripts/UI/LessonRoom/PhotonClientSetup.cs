using Assets.Scripts.Infrastructure;
using ExitGames.Client.Photon;
using Photon.Pun;

namespace Assets.Scripts.UI.LessonRoom
{
    /// <summary>
    /// 先生と生徒に共通の、Photon に接続する前の準備。
    /// </summary>
    public static class PhotonClientSetup
    {
        /// <summary>相手が確認できるよう自分のアプリバージョンを公開する。接続する前に呼ぶ。</summary>
        public static void Apply()
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable
            {
                { VersionObserver.VersionKey, CurrentAppVersion.Value.ToString() }
            });
        }
    }
}
