using System.Collections.Generic;
using System.Linq;

namespace Assets.Scripts.Domain.StaticValues
{
    /// <summary>
    /// メロディ一覧の決まりごと。
    /// </summary>
    public static class MelodyListRules
    {
        /// <summary>一覧に置けるメロディの数（組み込みを含む）。TeacherMain の一覧に並ぶ枠の数と揃える。</summary>
        public const int MaxMelodies = 27;

        /// <summary>
        /// メロディ名は一覧の中で重ならない。name がもう使われていれば、番号を付けて空いている名前にする（例: 3tone → 3tone (2)）。
        /// </summary>
        public static string ToUnusedName(string name, IReadOnlyCollection<string> usedNames)
        {
            string unusedName = name;
            for (int number = 2; usedNames.Contains(unusedName); number++)
            {
                unusedName = $"{name} ({number})";
            }
            return unusedName;
        }
    }
}
