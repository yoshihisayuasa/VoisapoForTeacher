using Assets.Scripts.Infrastructure;
using ExitGames.Client.Photon;
using Photon.Pun;

namespace Assets.Scripts.UI.LessonRoom
{
    /// <summary>
    /// 先生と生徒で揃えておく、Photon に接続する前の設定。
    /// </summary>
    public static class PhotonClientSetup
    {
        // 先生と生徒で違う値にすると別々の接続先として扱われ、生徒が部屋を見つけられなくなる。
        private const string GameVersion = "0.1";

        /// <summary>接続先を揃え、相手が確認できるよう自分のアプリバージョンを公開する。接続する前に呼ぶ。</summary>
        public static void Apply()
        {
            PhotonNetwork.GameVersion = GameVersion;
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable
            {
                { VersionObserver.VersionKey, CurrentAppVersion.Value.ToString() }
            });
        }
    }
}
