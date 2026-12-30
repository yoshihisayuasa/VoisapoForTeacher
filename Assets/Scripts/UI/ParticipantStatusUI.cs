using R3;
using TMPro;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 先生の画面で、生徒の在室状態を常時表示するステータステキスト。
    /// </summary>
    public sealed class ParticipantStatusUI : MonoBehaviour
    {
        private static readonly LocalizedMessage WaitingText = new(
            japanese: "相手の参加を待っています",
            english: "Waiting for the student");

        private static readonly LocalizedMessage LoggedInText = new(
            japanese: "相手がログインしました",
            english: "The student has logged in");

        private static readonly LocalizedMessage LoggedOutText = new(
            japanese: "相手がログアウトしました",
            english: "The student has logged out");

        private static readonly LocalizedMessage SelfDisconnectedText = new(
            japanese: "ログアウトしました",
            english: "You have logged out");

        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private ConnectionStatusObserver _observer;
        [SerializeField] private Color _loggedInColor = Color.blue;

        private Color _defaultColor;

        private void Start()
        {
            _defaultColor = _statusText.color;
            Show(WaitingText, _defaultColor);

            _observer.OnParticipantJoined
                .Subscribe(_ => Show(LoggedInText, _loggedInColor))
                .AddTo(this);

            _observer.OnParticipantLeft
                .Subscribe(_ => Show(LoggedOutText, _defaultColor))
                .AddTo(this);

            _observer.OnSelfDisconnected
                .Subscribe(_ => Show(SelfDisconnectedText, _defaultColor))
                .AddTo(this);
        }

        private void Show(LocalizedMessage message, Color color)
        {
            _statusText.text = message.ForCurrentLanguage();
            _statusText.color = color;
        }
    }
}
