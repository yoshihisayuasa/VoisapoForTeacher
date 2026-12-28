using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.Modules;
using Assets.Scripts.UI.MelodyUI;
using Assets.Scripts.UI.Modal;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// 起動時に MelodyManager のリストからメロディーボタンを自動生成
    /// </summary>
    public sealed class MelodyListBuilder : MonoBehaviour
    {
        private static readonly LocalizedMessage LoadFailedBody = new(
            japanese: "メロディを読み込めませんでした。Voisapoを再起動してください。",
            english: "Could not load your melodies. Please restart Voisapo.");

        private static readonly LocalizedMessage SaveFailedBody = new(
            japanese: "メロディ一覧の変更を保存できませんでした。このまま終了すると、変更前に戻ります。PCの空き容量を確認してください。",
            english: "Could not save the changes to your melody list. If you close Voisapo now, they will be lost. Please check your free disk space.");

        [SerializeField] private Button _buttonPrefab;
        [SerializeField] private List<Transform> _positionSlots;
        [SerializeField] private MelodyTrashDropZone _trashDropZone;

        private void Start()
        {
            StartCoroutine(BuildWhenReady());
        }

        private System.Collections.IEnumerator BuildWhenReady()
        {
            yield return null;

            EnsureSlotComponents();
            MelodyManager.Instance.GateLoaded(
                onLoaded: BuildAndSelectDefault,
                onFailed: ShowLoadFailed);
        }

        private void BuildAndSelectDefault()
        {
            Build();
            MelodyManager.Instance.ResetToDefault();
        }

        // 閉じられるようにすると、空の一覧に新しいメロディを足して保存でき、元の自作メロディが上書きされて消える。
        private void ShowLoadFailed()
        {
            ConfirmModalUI.ShowUnclosable(LoadFailedBody.ForCurrentLanguage());
        }

        private void ShowSaveFailed()
        {
            ConfirmModalUI.Show(SaveFailedBody.ForCurrentLanguage());
        }

        public void Build()
        {
            var manager = MelodyManager.Instance;
            ClearSlots();

            var entries = manager.GetAllMelodies();
            for (int i = 0; i < entries.Count; i++)
            {
                int idx = i;
                SavedMelody entry = entries[idx];

                Transform parent = GetSlotByPosition(entry.Position);
                if (parent == null)
                {
                    // 旧バージョンから上限を超えて引き継いだメロディ。枠が空くまで一覧に出さない（データは残る）。
                    continue;
                }

                var btn = Instantiate(_buttonPrefab, parent);

                // 位置・回転・スケールのリセットは Initialize 内の SetSlot が行う。
                var reorderItem = btn.GetComponent<DraggableMelodyButton>();
                reorderItem.Initialize(entry, this, parent);

                var text = btn.GetComponentInChildren<TMP_Text>();
                if (text != null)
                {
                    text.text = string.IsNullOrEmpty(entry.Melody.Name) ? $"Melody {idx + 1}" : entry.Melody.Name;
                }

                // 自作メロディの選択はプレミアム限定。組み込みメロディは無料のまま選べる。
                // どちらになるかは entry 自身が判断する。
                btn.GetComponent<PremiumGateButton>().Bind(
                    new MelodySelectGate(entry),
                    () => manager.SetCurrentMelody(entry.Melody));
            }
        }

        private void EnsureSlotComponents()
        {
            for (int i = 0; i < _positionSlots.Count; i++)
            {
                var slot = _positionSlots[i];
                var drop = slot.GetComponent<MelodyDropSlot>();
                drop.Initialize(this, i);
            }

            _trashDropZone.Initialize(this);
        }

        public int GetSlotIndex(Transform slot)
        {
            return _positionSlots.IndexOf(slot);
        }

        public void HandleDrop(DraggableMelodyButton item, int targetIndex)
        {
            int sourceIndex = GetSlotIndex(item.CurrentSlot);

            if (targetIndex == sourceIndex)
            {
                item.ResetToDragStart();
                return;
            }

            VacateSlot(targetIndex);

            item.SetSlot(_positionSlots[targetIndex], targetIndex);
            MelodyManager.Instance.SaveAllMelodies(onFailed: ShowSaveFailed);
        }

        /// <summary>
        /// 一番近い空き枠へ向けてボタンを1つずつずらし、targetIndex の枠を空ける。
        /// 後ろに空きがなければ前へずらす。ドラッグ中のボタンは元の枠を離れているので、空きは必ずある。
        /// </summary>
        private void VacateSlot(int targetIndex)
        {
            int emptyIndex = FindEmptySlot(targetIndex, step: 1);
            if (emptyIndex < 0)
            {
                emptyIndex = FindEmptySlot(targetIndex, step: -1);
            }

            int towardTarget = Math.Sign(targetIndex - emptyIndex);
            for (int i = emptyIndex; i != targetIndex; i += towardTarget)
            {
                GetItemInSlot(i + towardTarget).SetSlot(_positionSlots[i], i);
            }
        }

        /// <summary>startIndex から step の向きに探して最初の空き枠を返す。なければ -1。</summary>
        private int FindEmptySlot(int startIndex, int step)
        {
            for (int i = startIndex; i >= 0 && i < _positionSlots.Count; i += step)
            {
                if (GetItemInSlot(i) == null)
                {
                    return i;
                }
            }
            return -1;
        }

        private DraggableMelodyButton GetItemInSlot(int slotIndex)
        {
            var slot = _positionSlots[slotIndex];
            return slot.childCount > 0 ? slot.GetComponentInChildren<DraggableMelodyButton>() : null;
        }

        private Transform GetSlotByPosition(int position)
        {
            if (position < 0 || position >= _positionSlots.Count) return null;
            return _positionSlots[position];
        }

        private void ClearSlots()
        {
            for (int i = 0; i < _positionSlots.Count; i++)
            {
                var slot = _positionSlots[i];
                if (slot == null) continue;

                for (int j = slot.childCount - 1; j >= 0; j--)
                {
                    Destroy(slot.GetChild(j).gameObject);
                }
            }
        }

        public void HandleTrashDrop(DraggableMelodyButton item)
        {
            var entry = item.Entry;
            Destroy(item.gameObject);
            MelodyManager.Instance.RemoveMelody(entry, onSaveFailed: ShowSaveFailed);
            Build();
        }
    }
}
