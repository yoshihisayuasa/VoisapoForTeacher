using Assets.Scripts.Domain.StaticValues;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using Assets.Scripts.UI;
using Cysharp.Threading.Tasks;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using R3;
using System;
using System.Threading;
using UnityEngine;

namespace Assets.Scripts.UI.LessonRoom
{
    /// <summary>
    /// スタート画面に入った時点で Photon に接続してルームを作る（ID を発行する）。
    /// Photon の同時接続数（CCU）はルーム数ではなく接続数で数えられるため、
    /// 対面レッスンが選ばれたらルームごと接続を手放す。
    /// 接続に失敗したり途中で切れたりしたときは、間を置いて自動で接続し直し、新しい ID を発行する。
    /// </summary>
    public sealed class PhotonRoomCreator : MonoBehaviourPunCallbacks
    {
        private const string _gameVersion = "0.1";

        // つながらない間は接続枠を使わないので、回数の上限は設けずにこの間隔で試し続ける。
        private static readonly TimeSpan _retryInterval = TimeSpan.FromSeconds(3);

        private RoomId _pendingRoomId;

        private UniTaskCompletionSource _abandonment;

        // 画面に入ったときの発行と再接続の待ちを、対面レッスンが選ばれたときや画面を離れたときに取りやめる。
        private readonly CancellationTokenSource _issuing = new();

        private readonly Subject<RoomId> _onRoomCreated = new();
        public Observable<RoomId> OnRoomCreated => _onRoomCreated;

        private readonly Subject<string> _onConnectionError = new();
        public Observable<string> OnConnectionError => _onConnectionError;

        private void Start()
        {
            PhotonNetwork.GameVersion = _gameVersion;

            // 生徒が入室時に確認できるよう、先生のアプリバージョンを公開する。
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable
            {
                { VersionObserver.VersionKey, CurrentAppVersion.Value.ToString() }
            });

            IssueOnArrivalAsync().Forget();
        }

        /// <summary>
        /// 画面に入ったら ID を発行する。レッスンから戻ってきたときは前回の接続を手放し、
        /// 切断が終わってから発行する（切断中は ConnectUsingSettings が Photon に断られるため）。
        /// </summary>
        private async UniTaskVoid IssueOnArrivalAsync()
        {
            var canceled = await DisconnectAsync()
                .AttachExternalCancellation(_issuing.Token)
                .SuppressCancellationThrow();
            if (canceled)
            {
                return;
            }

            Issue();
        }

        /// <summary>
        /// 接続に失敗したり切れたりしたあと、間を置いて接続し直す。
        /// </summary>
        private async UniTaskVoid RetryAsync()
        {
            var canceled = await UniTask.Delay(_retryInterval, cancellationToken: _issuing.Token)
                .SuppressCancellationThrow();
            if (canceled)
            {
                return;
            }

            Issue();
        }

        private void OnDestroy()
        {
            _issuing.Cancel();
            _issuing.Dispose();

            // 発行が終わる前に画面を離れた場合、接続だけが残って同時接続数の枠を使い続けてしまう。
            // ルームに入れていない接続はここで手放す。
            if (!PhotonNetwork.InRoom)
            {
                PhotonNetwork.Disconnect();
            }

            _onRoomCreated.Dispose();
            _onConnectionError.Dispose();
        }

        /// <summary>
        /// 接続してルームIDを発行する。結果は OnRoomCreated か OnConnectionError で通知する。
        /// 呼ぶのは切断が終わったあとだけ（画面に入ったときと再接続）なので、接続は Photon に断られない。
        /// </summary>
        private void Issue()
        {
            PhotonNetwork.ConnectUsingSettings();
        }

        /// <summary>
        /// 発行済みのルームごと接続を手放し、切断が終わるまで待つ。対面レッスンを選んだとき、
        /// ルームに入ったまま同時接続数の枠を使い続けないようにするため。
        /// 発行や再接続の待ちが残っていれば、それも取りやめる（対面で始めた先生が接続枠を使い続けないように）。
        /// 切断は非同期で、待たずにシーンを移ると切断の通知がレッスン画面に届き
        /// 「接続が切れました」と出てしまうので、終わってから移ってもらう。
        /// </summary>
        public UniTask AbandonAsync()
        {
            _issuing.Cancel();
            return DisconnectAsync();
        }

        private UniTask DisconnectAsync()
        {
            var state = PhotonNetwork.NetworkClientState;
            if (state == ClientState.PeerCreated || state == ClientState.Disconnected)
            {
                return UniTask.CompletedTask;
            }

            _abandonment = new UniTaskCompletionSource();

            // 前回のレッスンから戻ってきたときの切断がまだ終わっていなければ、Photon はこの要求を断る。
            // その場合も、進行中の切断が終われば OnDisconnected が呼ばれる。
            PhotonNetwork.Disconnect();
            return _abandonment.Task;
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            _abandonment?.TrySetResult();

            // 画面に入ったとき（前回のレッスンの接続）や AbandonAsync で接続を手放した結果。エラーではない。
            if (cause == DisconnectCause.DisconnectByClientLogic)
            {
                return;
            }

            _onConnectionError.OnNext(cause.ToString());
            RetryAsync().Forget();
        }

        public override void OnConnectedToMaster()
        {
            CreateRoom();
        }

        public override void OnCreatedRoom()
        {
            var props = new Hashtable { { "isNewTeacher", true } };
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);
            _onRoomCreated.OnNext(_pendingRoomId);
        }

        public override void OnCreateRoomFailed(short returnCode, string message)
        {
            CreateRoom();
        }

        private void CreateRoom()
        {
            _pendingRoomId = RoomId.Generate();

            // レッスンは先生1人＋生徒1人の前提。運用ルールではなく Photon 自体に上限を守らせる。
            var options = new RoomOptions { MaxPlayers = LessonRules.MaxParticipants };
            PhotonNetwork.CreateRoom(_pendingRoomId.ToString(), options);
        }
    }
}
