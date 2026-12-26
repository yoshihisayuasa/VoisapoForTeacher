using Assets.Scripts.Infrastructure;
using Assets.Scripts.UI.MelodyUI;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 先生の操作でメロディ/メトロノームを止め、生徒へも停止を送る。
    /// 停止ボタンと聞き返しボタンが同じ止め方を使うため、UI から切り離してここに置く。
    /// 止まっているときに呼んでも何も起きない。
    /// </summary>
    public sealed class MelodyStopper
    {
        private readonly PianoNetworkGateway _network;

        public MelodyStopper(PianoNetworkGateway network)
        {
            _network = network;
        }

        public void Stop()
        {
            MelodyPlayer.Instance.StopByOperation();
            _network.SendStop();
        }
    }
}
