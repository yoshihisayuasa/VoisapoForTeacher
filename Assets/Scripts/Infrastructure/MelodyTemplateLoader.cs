using Assets.Scripts.Domain.Entities;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// メロディ作成用のテンプレートを Resources の JSON から読む。
    /// テンプレートは保存データではないので並び順（Position）は持たず、JSON に書かれた順に並ぶ。
    /// ファイルがなければ空の一覧を返し、読めない1件はスキップする。
    /// </summary>
    public static class MelodyTemplateLoader
    {
        private const string ResourceFileName = "MelodyCreateTemplate";

        public static IReadOnlyList<Melody> LoadTemplates()
        {
            var asset = Resources.Load<TextAsset>(ResourceFileName);
            if (asset == null)
            {
                Debug.LogError($"テンプレートJSONのロードに失敗: {ResourceFileName}");
                return new List<Melody>();
            }

            return MelodyJsonConverter.ToMelodies(asset.text, "テンプレートJSON");
        }
    }
}
