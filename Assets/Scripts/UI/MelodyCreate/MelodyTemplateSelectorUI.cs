using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Infrastructure;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Assets.Scripts.UI.MelodyCreate
{
    public sealed class MelodyTemplateSelectorUI : MonoBehaviour
    {
        private static readonly LocalizedMessage CaptionLabel = new(
            japanese: "テンプレート",
            english: "Template");

        [SerializeField] private TMP_Dropdown _dropdown;

        private IReadOnlyList<Melody> _templates;

        private void Start()
        {
            _templates = MelodyTemplateLoader.LoadTemplates();
            PopulateDropdown();
            _dropdown.onValueChanged.AddListener(OnValueChanged); // 初期値セット後に登録
        }

        private void PopulateDropdown()
        {
            var options = new List<TMP_Dropdown.OptionData> { new("") };
            foreach (var template in _templates)
            {
                options.Add(new(template.Name));
            }

            _dropdown.ClearOptions();
            _dropdown.AddOptions(options);
            ResetSelection();
        }

        private void OnValueChanged(int index)
        {
            if (index == 0) return;
            MelodyCreateManager.Instance.LoadTemplate(_templates[index - 1]);
            ResetSelection();
        }

        /// <summary>
        /// 未選択の表示（「テンプレート」）に戻す。ドロップダウンは選択中の項目を選び直しても通知しないため、
        /// 読み込むたびに戻し、編集したあとや消したあとに同じテンプレートを読み込み直せるようにする。
        /// </summary>
        private void ResetSelection()
        {
            _dropdown.value = 0;
            _dropdown.RefreshShownValue();
            _dropdown.captionText.text = CaptionLabel.ForCurrentLanguage();
        }
    }
}
