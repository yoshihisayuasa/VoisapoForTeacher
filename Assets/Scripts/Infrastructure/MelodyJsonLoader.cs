using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.StaticValues;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// メロディJSON ローダー／セーバー（純粋I/O・曲数制限なし）
    /// </summary>
    public static class MelodyJsonLoader
    {
        // ── 公開API ──────────────────────────────────────────────────

        /// <summary>
        /// メロディエントリリストを読み込む。フォーマットの新旧はファイル名で判別する。
        /// 新フォーマットは fileName、旧フォーマットは legacyFileName に保存されている前提。
        /// 旧フォーマットしか無ければ新フォーマットへ移行して書き出す。
        /// 新フォーマットが壊れていて1件も読めなければ、無かったものとして作り直す。
        /// ほかのソフトがつかんでいるなどでファイルを開けなければ、作り直さずに空を返す。
        /// 中身は無事かもしれず、作り直すと自作メロディを上書きしてしまうため。
        /// </summary>
        public static List<SavedMelody> LoadFromJsonResource(string fileName, string legacyFileName)
        {
            try
            {
                return LoadOrCreate(fileName, legacyFileName);
            }
            catch (Exception ex)
            {
                Debug.LogError($"メロディの読み込みエラー: {ex.Message}");
                return new List<SavedMelody>();
            }
        }

        /// <summary>
        /// 全メロディを保存する。並べ替え（位置の変更）もこれで保存する。
        /// 保存できなければ false を返す。前回保存した内容は残る。
        /// </summary>
        public static bool TrySaveAllMelodies(string fileName, IReadOnlyList<SavedMelody> entries)
        {
            return TrySave(GetPersistentPath(fileName), SerializeNew(entries));
        }

        // ── プライベートヘルパー ──────────────────────────────────────

        private static List<SavedMelody> LoadOrCreate(string fileName, string legacyFileName)
        {
            string path = GetPersistentPath(fileName);
            Debug.Log($"Persistent Path: {path}");

            // 1. 新フォーマットが既にあればそのまま読む。
            if (File.Exists(path))
            {
                var saved = MelodyJsonConverter.ToSavedMelodies(File.ReadAllText(path), "保存データ");
                if (saved.Count > 0)
                {
                    return saved;
                }

                // 削除できない組み込みメロディがあるため、正常な保存データが空になることはない。
                // 壊れているので脇へよけ、下の手順で作り直す。
                SetAsideBrokenFile(path);
            }

            // 2. 旧フォーマットが残っていれば移行して新フォーマットで書き出す。
            string legacyPath = GetPersistentPath(legacyFileName);
            if (File.Exists(legacyPath))
            {
                Debug.Log("旧フォーマットを検出。自動マイグレーションを実行します。");
                var legacy = LegacyMelodyMigration.Parse(File.ReadAllText(legacyPath));
                var migrated = MergeLegacyWithSeed(legacy, fileName);
                TrySave(path, SerializeNew(migrated));
                Debug.Log($"マイグレーション完了: {migrated.Count} 曲");
                return migrated;
            }

            // 3. どちらも無い初回起動はシード（Resources）から生成する。
            var seed = Resources.Load<TextAsset>(fileName);
            if (seed == null)
            {
                Debug.LogError($"シードJSONのロードに失敗: {fileName}");
                return new List<SavedMelody>();
            }
            TrySave(path, seed.text);
            return MelodyJsonConverter.ToSavedMelodies(seed.text, "シードJSON");
        }

        /// <summary>
        /// ファイルへ保存する。ディスクの空き不足などで失敗したら、ログを残して false を返す。
        /// 読み込みの途中（初回起動・移行）では、失敗してもそのまま続ける。止めると、メロディが1つも使えなくなるため。
        /// </summary>
        private static bool TrySave(string path, string text)
        {
            try
            {
                WriteSafely(path, text);
                Debug.Log($"メロディを保存しました: {path}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"JSON保存エラー: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 壊れた保存データを別名で残す。作り直したデータで上書きすると、自作メロディを救い出せなくなるため。
        /// </summary>
        private static void SetAsideBrokenFile(string path)
        {
            string brokenPath = $"{path}.broken-{DateTime.Now:yyyyMMddHHmmss}";
            File.Move(path, brokenPath);
            Debug.LogError($"保存データを読めないため作り直します。元のファイル: {brokenPath}");
        }

        /// <summary>
        /// 一時ファイルに書き終えてから本体と入れ替える。
        /// 本体へ直接書くと、書き込み中にアプリが止まったとき、前回保存した内容まで失われるため。
        /// </summary>
        private static void WriteSafely(string path, string text)
        {
            string tempPath = path + ".tmp";
            using (var stream = new FileStream(tempPath, FileMode.Create))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(text);
                writer.Flush();
                // 入れ替えたあとの電源断で中身が欠けないよう、ディスクまで書き切る。
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(path))
            {
                File.Replace(tempPath, path, null);
                return;
            }
            File.Move(tempPath, path);
        }

        private static string GetPersistentPath(string fileName)
            => Path.Combine(Application.persistentDataPath, fileName + ".json");

        private static string SerializeNew(IReadOnlyList<SavedMelody> entries)
        {
            var wrapper = new MelodyListWrapper { Melodies = new List<MelodyData>() };
            foreach (var entry in entries)
            {
                wrapper.Melodies.Add(MelodyJsonConverter.ToData(entry.Melody, entry.Position));
            }
            return JsonUtility.ToJson(wrapper, true);
        }

        /// <summary>
        /// 旧フォーマットを移行する。シードの組み込みメロディ（削除フラグ付き）を土台に、
        /// 旧データの自作メロディをすべて追加してマージする。
        /// </summary>
        private static List<SavedMelody> MergeLegacyWithSeed(IReadOnlyList<Melody> legacy, string fileName)
        {
            var builtIns = LoadSeedBuiltIns(fileName);
            var merged = new List<SavedMelody>(builtIns);

            var usedNames = new HashSet<string>();
            foreach (var entry in builtIns)
            {
                usedNames.Add(entry.Melody.Name);
            }

            foreach (var melody in legacy)
            {
                // 旧データには、組み込みメロディも自作メロディと並んで入っている。同じものがシードにあるので加えない。
                if (builtIns.Exists(e => melody.IsCopyOf(e.Melody)))
                {
                    continue;
                }

                // メロディ名はアプリ全体で一意とする（作成時も MelodyManager.ContainsMelodyWithName で同名を弾いている）。
                // 旧フォーマットは一意性を保証しないので、重なるときは番号を付ける。弾くと、自作メロディが消えてしまう。
                string name = MelodyListRules.ToUnusedName(melody.Name, usedNames);
                usedNames.Add(name);
                // 位置は下でまとめて付け直すので、ここでは仮の 0 を入れる。
                merged.Add(new SavedMelody(melody.WithName(name), 0));
            }

            for (int i = 0; i < merged.Count; i++)
            {
                merged[i].SetPosition(i);
            }
            return merged;
        }

        // シード（Resources）の組み込みメロディを読み込む。組み込みの削除フラグはシードJSONが持つ。
        private static List<SavedMelody> LoadSeedBuiltIns(string fileName)
        {
            var textAsset = Resources.Load<TextAsset>(fileName);
            if (textAsset == null)
            {
                Debug.LogError($"シードJSONのロードに失敗: {fileName}");
                return new List<SavedMelody>();
            }
            return MelodyJsonConverter.ToSavedMelodies(textAsset.text, "シードJSON");
        }
    }
}
