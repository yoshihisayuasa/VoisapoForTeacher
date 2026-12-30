using Assets.Scripts.Domain.ValueObjects;

namespace Assets.Scripts.Domain.StaticValues
{
    /// <summary>
    /// レッスンの構成ルール。
    /// </summary>
    public static class LessonRules
    {
        /// <summary>レッスンの参加人数上限（先生1人＋生徒1人）。</summary>
        public const int MaxParticipants = 2;

        /// <summary>レッスンの相手に必要なアプリのバージョン。これより古い相手とは正しく動かない。</summary>
        public static AppVersion MinimumPeerVersion { get; } = new("2.0.0");
    }
}
