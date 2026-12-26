using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Assets.Scripts.Infrastructure;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// STOPボタンのUI。押下（またはスペースキー）で再生中メロディ/メトロノームと録音の聞き返しを止め、
    /// 先生は停止を生徒へ送信する（色は一切変更しない）。止め方は MelodyStopper に委ねる。
    /// 先生シーンにのみ存在するため、生徒向けのガードは持たない。
    /// </summary>
    public sealed class StopUI : MonoBehaviour
    {
        [SerializeField] private Button _stopButton;

        [SerializeField]
        [Tooltip("停止を生徒へ送るPhotonゲートウェイ。先生シーンで割り当てる")]
        private PianoNetworkGateway _network;

        private MelodyStopper _stopper;

        private void Awake()
        {
            _stopper = new MelodyStopper(_network);
        }

        private void OnEnable()
        {
            _stopButton.onClick.AddListener(Stop);
        }

        private void OnDisable()
        {
            _stopButton.onClick.RemoveListener(Stop);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.spaceKey.wasPressedThisFrame)
            {
                Stop();
            }
        }

        private void Stop()
        {
            _stopper.Stop();
            PhraseRecorder.Instance.StopPlayback();
        }
    }
}
