using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.StaticValues;
using Assets.Scripts.Domain.ValueObjects;
using UnityEngine;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// マイクを開きっぱなしのリングバッファとして扱い、任意の区間だけを切り出す。
    ///
    /// フレーズごとに Microphone.Start / End を繰り返すと、そのたびにOSがオーディオデバイスを
    /// 開き直すため、再生中のピアノ音量が一瞬変わる。開閉は録音の有効化・無効化のときだけに限り、
    /// フレーズの区切りは書き込み位置を覚えるだけで表す。
    /// </summary>
    public sealed class MicrophoneCapture
    {
        private readonly string _deviceName;

        private AudioClip _buffer;

        // 切り出しの終わりの位置。開いている間は今の書き込み位置、閉じたあとは閉じた時点の位置。
        // 開く前は起点が作られないので呼ばれない。
        private System.Func<int> _endPosition;

        // 切り出しは周ごとに走る。リングバッファ全体（上限秒ぶん）の読み出し先は使い回す。
        private float[] _whole;

        public MicrophoneCapture(string deviceName)
        {
            _deviceName = deviceName;
        }

        /// <summary>選べるマイクの名前。</summary>
        public static string[] AvailableDevices => Microphone.devices;

        /// <summary>同じマイクを指しているか。</summary>
        public bool IsSameDevice(string deviceName)
        {
            return _deviceName == deviceName;
        }

        /// <summary>マイクを開く。開けなければ false。</summary>
        public bool Open()
        {
            try
            {
                _buffer = Microphone.Start(_deviceName, true, RecordingRules.MaxPhraseSec, RecordingRules.SampleRate);
            }
            catch (System.Exception)
            {
                _buffer = null;
            }
            _endPosition = () => Microphone.GetPosition(_deviceName);
            return _buffer != null;
        }

        /// <summary>
        /// マイクを閉じる。閉じたあとも、閉じた時点までは切り出せる。
        /// 録音を止めた瞬間や、歌い終わりを待っている間に止めたときも、そこまでの声を残すため。
        /// </summary>
        public void Close()
        {
            int closedAt = Microphone.GetPosition(_deviceName);
            _endPosition = () => closedAt;
            Microphone.End(_deviceName);
        }

        /// <summary>これ以降を、弾き始めた phrase の1フレーズとして切り出す起点を返す。</summary>
        public CaptureStart MarkStart(PlayedPhrase phrase)
        {
            return CaptureStart.At(this, _buffer, Microphone.GetPosition(_deviceName), Time.realtimeSinceStartupAsDouble, phrase);
        }

        /// <summary>
        /// 起点から現在まで（閉じていれば閉じた時点まで）を、頭の無音を落として切り出す。長さが無ければ null。
        /// 起点を取ったあとにマイクを開き直したなら、その録音はもう残っていないので null。
        /// </summary>
        internal AudioClip ExtractSince(AudioClip markedBuffer, int startPosition, double startTime)
        {
            // Unity の == は破棄済みを null と同じに扱うため、参照そのもので比べる
            if (!ReferenceEquals(markedBuffer, _buffer))
            {
                return null;
            }

            int total = _buffer.samples;
            int end = _endPosition();
            int start = startPosition;
            int length = end - start;
            if (length < 0)
            {
                length += total;
            }
            if (Time.realtimeSinceStartupAsDouble - startTime >= RecordingRules.MaxPhraseSec)
            {
                // 上限を超えた分はリングバッファ上で上書き済みなので、直近の上限秒ぶんだけを残す
                start = end;
                length = total;
            }
            if (length <= 0)
            {
                return null;
            }
            return CreateClip(start, length, total);
        }

        private AudioClip CreateClip(int start, int length, int total)
        {
            int channels = _buffer.channels;
            if (_whole == null || _whole.Length != total * channels)
            {
                _whole = new float[total * channels];
            }
            _buffer.GetData(_whole, 0);

            var samples = new float[length * channels];
            for (int i = 0; i < length; i++)
            {
                int source = ((start + i) % total) * channels;
                for (int channel = 0; channel < channels; channel++)
                {
                    samples[i * channels + channel] = _whole[source + channel];
                }
            }

            return CreateClipFromOnset(samples, channels);
        }

        // 頭の無音（スピーカーとマイクの遅れぶん）を落とし、音の出だしから始まるクリップにする。
        // 聴き直しでは声と鍵盤を同時に走らせるため、無音が残ると鍵盤が声より先に進む。
        private AudioClip CreateClipFromOnset(float[] samples, int channels)
        {
            int onset = SoundOnset.FindFrame(samples, channels, _buffer.frequency);
            int length = samples.Length / channels - onset;
            var trimmed = new float[length * channels];
            System.Array.Copy(samples, onset * channels, trimmed, 0, trimmed.Length);

            var clip = AudioClip.Create(_buffer.name, length, channels, _buffer.frequency, false);
            clip.SetData(trimmed, 0);
            return clip;
        }
    }
}
