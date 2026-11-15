namespace Assets.Scripts.Domain.ValueObjects
{
    using System;

    public sealed class PianoNote : ValueObject<PianoNote>, IComparable<PianoNote>
    {
        /// <summary>ルート音の既定値（C4）。</summary>
        public static PianoNote DefaultRoot => new(PianoNoteEnum.C4);

        private readonly PianoNoteEnum _note;

        public int Index => (int)_note;

        /// <summary>
        /// 黒鍵（#）の音か。enum は C から半音ずつ並んでいるので、
        /// オクターブ内の位置が C#, D#, F#, G#, A#（1, 3, 6, 8, 10）なら黒鍵。
        /// </summary>
        public bool IsSharp => Index % Interval.Octave.Value is 1 or 3 or 6 or 8 or 10;

        /// <summary>
        /// 音名表記（例: C2Sharp → C#2）。画面表示と音源ファイル名の両方がこの表記に従う。
        /// enum名は「音名1文字＋オクターブ1桁（＋Sharp）」で定義する前提。
        /// </summary>
        public string DisplayText
        {
            get
            {
                string name = _note.ToString();
                return IsSharp ? $"{name[0]}#{name[1]}" : name;
            }
        }

        public PianoNote(PianoNoteEnum note)
        {
            _note = note;
        }

        /// <summary>
        /// delta だけ移動した鍵盤を返す。keyCount 鍵の鍵盤からはみ出す場合は端に収める。
        /// </summary>
        public PianoNote MovedBy(int delta, int keyCount)
        {
            int idx = Math.Clamp(Index + delta, 0, keyCount - 1);
            return new PianoNote((PianoNoteEnum)idx);
        }

        /// <summary>
        /// interval だけ離れた音を返す。鍵盤外の音もあえて表現できる。
        /// 音域チェック（PianoKeyRange.IsWithinKeyboard）は根音＋インターバルの結果が
        /// 鍵盤に収まるかで演奏可否を判定するため、ここで端に丸めたり例外にしたりすると
        /// チェック自体が成立しなくなる。
        /// </summary>
        public static PianoNote operator +(PianoNote baseNote, Interval interval)
        {
            return new PianoNote((PianoNoteEnum)(baseNote.Index + interval.Value));
        }

        /// <summary>root から見たこの音のインターバルを返す（この音のほうが高ければ正）。</summary>
        public static Interval operator -(PianoNote note, PianoNote root)
        {
            return new Interval(note.Index - root.Index);
        }

        /// <summary>音の高さの順に並べる（低いほうが小さい）。</summary>
        public int CompareTo(PianoNote other)
        {
            return Index.CompareTo(other.Index);
        }

        protected override bool EqualsCore(PianoNote other)
        {
            return Index == other.Index;
        }

        protected override int GetHashCodeCore()
        {
            return Index.GetHashCode();
        }
    }
}
