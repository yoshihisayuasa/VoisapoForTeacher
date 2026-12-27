using Assets.Scripts.Domain.StaticValues;
using Assets.Scripts.Domain.ValueObjects;
using System.Linq;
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
        private readonly IMicrophonePermission _permission;

        private AudioClip _buffer;

        // 開いたときにつながっていたマイクの一覧。抜き差しがあったかを見分けるために持つ。
        private string[] _devicesAtOpen = System.Array.Empty<string>();

        // 切り出しの終わりの位置。開いている間は今の書き込み位置、閉じたあとは閉じた時点の位置。
        // 開く前は起点が作られないので呼ばれない。
        private System.Func<int> _endPosition;

        public MicrophoneCapture(string deviceName, IMicrophonePermission permission)
        {
            _deviceName = deviceName;
            _permission = permission;
        }

        /// <summary>選べるマイクの名前。</summary>
        public static string[] AvailableDevices => Microphone.devices;

        /// <summary>マイクの使用を許可するか、ユーザーがまだ答えていないか。</summary>
        public bool IsAwaitingPermission => _permission.IsUndetermined;

        /// <summary>同じマイクを指しているか。</summary>
        public bool IsSameDevice(string deviceName)
        {
            return _deviceName == deviceName;
        }

        /// <summary>devices の中で、このマイクが何番目か。既定のマイク（名前なし）や、一覧にないマイクなら -1。</summary>
        public int IndexIn(string[] devices)
        {
            return System.Array.IndexOf(devices, _deviceName);
        }

        /// <summary>
        /// 開いたマイクで録り続けられるか。開いたあとにマイクの抜き差しがあれば false（開き直すこと）。
        /// マイクが抜かれても Microphone.IsRecording は true のままのことがあるため、一覧の変化でも見分ける。
        /// 既定のマイクは名前を持たず、一覧に残っているかを調べられないので、一覧全体を比べる。
        /// </summary>
        public bool CanKeepRecording()
        {
            return Microphone.IsRecording(_deviceName) && _devicesAtOpen.SequenceEqual(AvailableDevices);
        }

        /// <summary>
        /// マイクを開く。開けないか、使用を拒否されていれば false。
        /// 開くたびに新しいバッファが作られるので、前のバッファは破棄する（AudioClip は GC で消えない）。
        /// 前のバッファで取った起点は、開き直したあとは切り出せない（null になる）ので、破棄しても問題ない。
        /// </summary>
        public bool Open()
        {
            Object.Destroy(_buffer);
            _devicesAtOpen = AvailableDevices;
            _buffer = StartMicrophone();
            _endPosition = () => Microphone.GetPosition(_deviceName);
            return _buffer != null;
        }

        // 開けなければ null。macOS では拒否されていても開けてしまい、無音が録れるため、先に許可を確かめる。
        private AudioClip StartMicrophone()
        {
            if (_permission.IsDenied)
            {
                return null;
            }
            try
            {
                return Microphone.Start(_deviceName, true, RecordingRules.MaxPhraseSec, RecordingRules.SampleRate);
            }
            catch (System.Exception)
            {
                return null;
            }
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

        /// <summary>
        /// マイクを閉じてバッファを破棄する。このマイクをもう使わないときに呼ぶ。
        /// 破棄したあとは、取ってあった起点からも切り出せない（null になる）。
        /// </summary>
        public void Release()
        {
            Close();
            Object.Destroy(_buffer);
            _buffer = null;
        }

        /// <summary>これ以降を、弾き始めた phrase の1フレーズとして切り出す起点を返す。</summary>
        public CaptureStart MarkStart(PlayedPhrase phrase)
        {
            return CaptureStart.At(this, _buffer, Microphone.GetPosition(_deviceName), Time.realtimeSinceStartupAsDouble, phrase);
        }

        /// <summary>
        /// 起点から現在まで（閉じていれば閉じた時点まで）を切り出す。長さが無ければ null。
        /// 起点を取ったあとにマイクを開き直したなら、その録音はもう残っていないので null。
        /// 開いたあとにマイクが抜かれたなら、途中で切れた声や無音が混ざりうるので null。
        /// </summary>
        internal AudioClip ExtractSince(AudioClip markedBuffer, int startPosition, double startTime)
        {
            // Unity の == は破棄済みを null と同じに扱うため、参照そのもので比べる
            if (!ReferenceEquals(markedBuffer, _buffer))
            {
                return null;
            }

            if (IsAnyDeviceUnplugged())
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
            return CreateClip(start, length);
        }

        // 開いたときにつながっていたマイクが抜かれたか。新しく挿されただけなら、録音は続いているので false。
        // 既定のマイクは名前を持たず、どれが抜かれたかを見分けられないので、1つでも消えていれば抜かれたとみなす。
        private bool IsAnyDeviceUnplugged()
        {
            return _devicesAtOpen.Except(AvailableDevices).Any();
        }

        // 切り出す区間だけを読む。GetData は末尾を越えると先頭に戻って読み続けるので、
        // リングバッファの折り返しをまたぐ区間もそのまま読める。
        private AudioClip CreateClip(int start, int length)
        {
            var samples = new float[length * _buffer.channels];
            _buffer.GetData(samples, start);

            var clip = AudioClip.Create(_buffer.name, length, _buffer.channels, _buffer.frequency, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
