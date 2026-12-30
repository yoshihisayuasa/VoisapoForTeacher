using Assets.Scripts.Domain.ValueObjects;
using R3;

namespace Assets.Scripts.UI
{
    public sealed class BPMManager
    {
        public static BPMManager Instance { get; } = new BPMManager();

        /// <summary>
        /// 現在のテンポ。
        /// </summary>
        public BPM Current { get; private set; } = new(120);

        private readonly Subject<BPM> _bpmChanged = new();
        public Observable<BPM> BpmChanged => _bpmChanged;

        public float SecondPerBeat => Current.SecondPerBeat;
        public float KeyFadeOutSeconds => Current.KeyFadeOutSeconds;

        public void Increment()
        {
            Apply(Current.Increment());
        }

        public void Decrement()
        {
            Apply(Current.Decrement());
        }

        /// <summary>
        /// 絶対値でBPMを設定する。先生からの同期受信に使う。
        /// </summary>
        public void SetValue(int value)
        {
            Apply(new BPM(value));
        }

        private void Apply(BPM bpm)
        {
            Current = bpm;
            _bpmChanged.OnNext(bpm);
        }
    }
}