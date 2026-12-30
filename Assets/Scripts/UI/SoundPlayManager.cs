using R3;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 「音を再生する側か」の状態を保持・通知する純粋な状態オブジェクト。
    /// UI も Unity ライフサイクルも持たないため、先生・生徒どちらのビルドからも参照できる。
    /// 先生ビルドは SoundPlayUI（UI/入力）が、生徒ビルドは PianoNetworkGateway（受信）が駆動する。
    /// </summary>
    public sealed class SoundPlayManager
    {
        public static SoundPlayManager Instance { get; } = new();

        private readonly ReactiveProperty<bool> _isSoundPlay = new(false);

        public bool IsSoundPlay => _isSoundPlay.Value;

        /// <summary>変化したときだけ流す（購読した時点の値は流さない）。</summary>
        public Observable<bool> OnStateChanged => _isSoundPlay.Skip(1);

        // ── 先生専用：再生側の「意図」（トグル選択）と接続相手の有無から実効状態を決める ──
        private readonly ReactiveProperty<bool> _teacherIntent = new(false);
        private readonly ReactiveProperty<bool> _studentConnected = new(false);

        public Observable<bool> TeacherIntent => _teacherIntent;

        /// <summary>
        /// 再生側を選べるか。生徒がいなければ鳴らせるのは先生だけなので、選択そのものが成り立たない。
        /// </summary>
        public ReadOnlyReactiveProperty<bool> CanChooseSide => _studentConnected;

        /// <summary>
        /// 受信した再生状態をそのまま実効状態へ反映する（生徒ビルドの受信、および内部の再計算から呼ぶ）。
        /// </summary>
        public void SetState(bool value)
        {
            _isSoundPlay.Value = value;
        }

        /// <summary>
        /// 先生が選んだ再生側（トグル）の意図を設定する。生徒がいない間は選べないため、意図は常にオフになる。
        /// </summary>
        public void SetTeacherIntent(bool value)
        {
            ApplyTeacherIntent(value && _studentConnected.Value);
        }

        /// <summary>
        /// 生徒が接続しているかを反映する。生徒がいなければ先生自身が鳴らす。
        /// 退室時は意図もオフに戻す。残すと、再入室した瞬間に先生側で鳴る状態から始まってしまう。
        /// </summary>
        public void SetStudentConnected(bool connected)
        {
            _studentConnected.Value = connected;
            ApplyTeacherIntent(_teacherIntent.Value && connected);
        }

        private void ApplyTeacherIntent(bool value)
        {
            _teacherIntent.Value = value;
            RecomputeForTeacher();
        }

        /// <summary>
        /// 生徒がいれば先生の意図に従い、いなければ先生が鳴らす。
        /// </summary>
        private void RecomputeForTeacher()
        {
            SetState(!_studentConnected.Value || _teacherIntent.Value);
        }
    }
}
