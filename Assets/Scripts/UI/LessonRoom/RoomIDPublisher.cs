using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.UI;
using Cysharp.Threading.Tasks;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Assets.Scripts.UI.LessonRoom
{
    /// <summary>
    /// スタート画面。ルームIDは画面に入った時点で発行する（失敗したら自動で再接続する）。
    /// 対面レッスンはいつでも始められる（発行中・発行済みでも接続を手放して始める）。
    /// オンラインレッスンは ID の発行が終わってから始められる。
    /// </summary>
    public sealed class RoomIDPublisher : MonoBehaviour
    {
        private static readonly LocalizedMessage ConnectingText = new(
            japanese: "接続中...",
            english: "Connecting...");

        private static readonly LocalizedMessage ConnectionFailedText = new(
            japanese: "インターネット接続を確認してください。再接続しています...",
            english: "Please check your internet connection. Reconnecting...");

        [SerializeField] private TMP_Text _roomIdText;
        [FormerlySerializedAs("_startButton")]
        [SerializeField] private Button _inPersonStartButton;
        [SerializeField] private Button _onlineStartButton;
        private readonly string _nextSceneName = "TeacherMain";
        [SerializeField] private PhotonRoomCreator _photonRoomCreator;

        // 発行が終わったときに作る。オンラインの開始ボタンは発行が終わるまで押せないので、
        // 押された時点では必ず入っている。
        private OnlineLesson _onlineLesson;

        private void Start()
        {
            // 発行は PhotonRoomCreator が画面に入った時点で始める。
            _roomIdText.text = ConnectingText.ForCurrentLanguage();
            _onlineStartButton.interactable = false;

            _inPersonStartButton.onClick.AddListener(() => StartInPersonAsync().Forget());
            _onlineStartButton.onClick.AddListener(OnOnlineStartClicked);

            _photonRoomCreator.OnRoomCreated
                .Subscribe(OnRoomCreated)
                .AddTo(this);

            _photonRoomCreator.OnConnectionError
                .Subscribe(_ => OnConnectionError())
                .AddTo(this);
        }

        private void OnRoomCreated(RoomId roomId)
        {
            _onlineLesson = new OnlineLesson(roomId);
            _onlineLesson.ShowRoomId(_roomIdText);
            _onlineStartButton.interactable = true;
        }

        private void OnConnectionError()
        {
            // ID が出たあとに切れた場合も、その ID はもう使えない。再接続で新しい ID が出るまで開始させない。
            // ID 用の大きな文字のままだと長い文が収まらないので、この表示だけ小さくする。
            _roomIdText.text = $"<size=60%>{ConnectionFailedText.ForCurrentLanguage()}</size>";
            _onlineStartButton.interactable = false;
        }

        private async UniTaskVoid StartInPersonAsync()
        {
            // 切断を待つ間に開始を重ねて押されないようにする。
            _inPersonStartButton.interactable = false;
            _onlineStartButton.interactable = false;

            await _photonRoomCreator.AbandonAsync();

            LessonModeHolder.Set(new InPersonLesson());
            SceneManager.LoadScene(_nextSceneName);
        }

        private void OnOnlineStartClicked()
        {
            LessonModeHolder.Set(_onlineLesson);
            SceneManager.LoadScene(_nextSceneName);
        }
    }
}
