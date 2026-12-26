using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.UI.Modal;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI.LessonRoom
{
    public sealed class RoomJoinUI : MonoBehaviour
    {
        private const string _loginLabel = "Login";
        private const string _logoutLabel = "Logout";

        private static readonly LocalizedMessage RoomNotFoundBody = new(
            japanese: "ログインできませんでした。IDを確認してください。",
            english: "Login failed. Please check the ID.");

        private static readonly LocalizedMessage RoomFullBody = new(
            japanese: "前の接続が残っています。10秒ほどまってからもう一度お試しください。",
            english: "Your previous connection is still active. Please wait about 10 seconds and try again.");

        [SerializeField] private TMP_InputField _inputField;
        [SerializeField] private Button _joinButton;
        [SerializeField] private TMP_Text _buttonLabel;
        [SerializeField] private PhotonRoomJoiner _photonRoomJoiner;

        private bool _isJoined;
        private bool _isBusy = false;

        private void Start()
        {
            _inputField.contentType = TMP_InputField.ContentType.IntegerNumber;
            _inputField.characterLimit = RoomId.Digits;

            _joinButton.onClick.AddListener(OnButtonClicked);
            _inputField.onValueChanged.AddListener(_ => RefreshButton());
            _inputField.onSubmit.AddListener(_ => OnButtonClicked());

            _photonRoomJoiner.OnRoomJoined
                .Subscribe(_ => OnJoined())
                .AddTo(this);

            _photonRoomJoiner.OnRoomLeft
                .Subscribe(_ => OnLeft())
                .AddTo(this);

            _photonRoomJoiner.OnRoomNotFound
                .Subscribe(_ => OnJoinFailed(RoomNotFoundBody))
                .AddTo(this);

            _photonRoomJoiner.OnRoomFull
                .Subscribe(_ => OnJoinFailed(RoomFullBody))
                .AddTo(this);

            _photonRoomJoiner.OnConnectionError
                .Subscribe(_ => OnDisconnected())
                .AddTo(this);

            RefreshButton();
        }

        private bool CanInteract()
        {
            if (_isBusy)
            {
                return false;
            }

            return _isJoined || RoomId.TryParse(_inputField.text, out _);
        }

        private void RefreshButton()
        {
            _joinButton.interactable = CanInteract();
            _buttonLabel.text = _isJoined ? _logoutLabel : _loginLabel;
            _inputField.interactable = !_isJoined;
        }

        private void OnButtonClicked()
        {
            if (_isBusy)
            {
                return;
            }

            if (_isJoined)
            {
                BeginBusy();
                _photonRoomJoiner.Leave();
                return;
            }

            if (RoomId.TryParse(_inputField.text, out var roomId))
            {
                BeginBusy();
                _photonRoomJoiner.Join(roomId);
            }
        }

        private void BeginBusy()
        {
            _isBusy = true;
            RefreshButton();
        }

        private void OnJoined()
        {
            _isJoined = true;
            _isBusy = false;
            RefreshButton();
        }

        private void OnLeft()
        {
            _isJoined = false;
            _isBusy = false;
            RefreshButton();
        }

        private void OnJoinFailed(LocalizedMessage body)
        {
            _isBusy = false;
            RefreshButton();
            ConfirmModalUI.Show(body.ForCurrentLanguage());
        }

        private void OnDisconnected()
        {
            _isJoined = false;
            _isBusy = false;
            RefreshButton();
        }
    }
}
