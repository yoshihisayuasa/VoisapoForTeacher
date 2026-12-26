using Assets.Scripts.Domain.ValueObjects;
using R3;

namespace Assets.Scripts.UI
{
    public sealed class BPMManager
    {
        public static BPMManager Instance { get; } = new BPMManager();

        private BPM _bpm = new(120);
        private readonly Subject<BPM> _bpmChanged = new();
        public Observable<BPM> BpmChanged => _bpmChanged;

        public float SecondPerBeat => _bpm.SecondPerBeat;
        public float KeyFadeOutSeconds => _bpm.KeyFadeOutSeconds;

        /// <summary>
        /// 現在のテンポ。
        /// </summary>
        public BPM Current => _bpm;


        public void Increment()
        {
            _bpm = _bpm.Increment();
            _bpmChanged.OnNext(_bpm);
        }
        public void Decrement()
        {
            _bpm = _bpm.Decrement();
            _bpmChanged.OnNext(_bpm);
        }

        /// <summary>
        /// 絶対値でBPMを設定する。先生からの同期受信に使う。
        /// </summary>
        public void SetValue(int value)
        {
            _bpm = new BPM(value);
            _bpmChanged.OnNext(_bpm);
        }

    }
}