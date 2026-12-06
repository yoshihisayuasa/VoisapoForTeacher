using System;
using System.Globalization;

namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// レッスンのルームID。先生のアプリが発行し、生徒が入力して入室する。
    /// 数字 Digits 文字ちょうど（0000〜9999。先頭の 0 も含む）。
    /// 作れるのは Generate（発行）か TryParse（入力の読み取り）だけで、どちらもこの形を守る。
    /// </summary>
    public sealed class RoomId : ValueObject<RoomId>
    {
        public const int Digits = 4;

        private static readonly Random _random = new();

        private readonly string _value;

        private RoomId(string value)
        {
            _value = value;
        }

        /// <summary>新しいルームIDを発行する。</summary>
        public static RoomId Generate()
        {
            return new RoomId(_random.Next(0, 10000).ToString("D4", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// 入力された文字列をルームIDとして読む。数字 Digits 文字ちょうどでなければ false。
        /// int.TryParse（NumberStyles.None）で、符号・空白・数字以外をはじく。
        /// </summary>
        public static bool TryParse(string text, out RoomId roomId)
        {
            if (text != null
                && text.Length == Digits
                && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                roomId = new RoomId(text);
                return true;
            }
            roomId = null;
            return false;
        }

        /// <summary>ルームIDの数字。Photon のルーム名と表示に使う。</summary>
        public override string ToString()
        {
            return _value;
        }

        protected override bool EqualsCore(RoomId other)
        {
            return _value == other._value;
        }

        protected override int GetHashCodeCore()
        {
            return _value.GetHashCode();
        }
    }
}
