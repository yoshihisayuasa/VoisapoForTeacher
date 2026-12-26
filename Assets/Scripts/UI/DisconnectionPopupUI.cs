using Assets.Scripts.UI.Modal;
using R3;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// ログアウト系イベントで確認ポップアップを表示する。
    /// 相手が退室したとき（先生シーンなら生徒、生徒シーンなら先生）と、
    /// 自分の接続が切れたときに、それぞれの本文を表示する。
    /// </summary>
    public sealed class DisconnectionPopupUI : MonoBehaviour
    {
        private static readonly LocalizedMessage ParticipantLeftBody = new(
            japanese: "相手がログアウトしました。",
            english: "The other participant has logged out");

        // 演奏画面ではつなぎ直せない。退室すると、スタート画面で新しいルームIDが発行される。
        private static readonly LocalizedMessage TeacherDisconnectedBody = new(
            japanese: "サーバーとの接続が切れました。退室して、レッスンを始め直してください。",
            english: "Disconnected from the server. Please exit and start the lesson again.");

        // 生徒アプリはバックグラウンドに回ると自分から切断する（PhotonRoomJoiner）。
        // 回線の確認を促すと、アプリを切り替えて戻っただけの生徒に回線を疑わせてしまう。
        private static readonly LocalizedMessage StudentDisconnectedBody = new(
            japanese: "サーバーとの接続が切れました。もう一度ログインしてください。",
            english: "Disconnected from the server. Please log in again.");

        private static LocalizedMessage DisconnectedBody =>
            AppMode.IsTeacher ? TeacherDisconnectedBody : StudentDisconnectedBody;

        [SerializeField] private ConnectionStatusObserver _observer;

        private void Start()
        {
            _observer.OnParticipantLeft
                .Subscribe(_ => ConfirmModalUI.Show(ParticipantLeftBody.ForCurrentLanguage()))
                .AddTo(this);

            _observer.OnSelfDisconnected
                .Subscribe(_ => ConfirmModalUI.Show(DisconnectedBody.ForCurrentLanguage()))
                .AddTo(this);
        }

    }
}
