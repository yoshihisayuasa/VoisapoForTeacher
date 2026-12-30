using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Infrastructure;
using System.Collections.Generic;
using System.Linq;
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
            _dropdown.onValueChanged.AddListener(OnValueChanged);
        }

        private void PopulateDropdown()
        {
            // 先頭は「未選択」を表す空の項目。テンプレートはその後ろに並ぶので、番号が1つずれる。
            var options = new List<string> { "" };
            options.AddRange(_templates.Select(template => template.Name));

            _dropdown.ClearOptions();
            _dropdown.AddOptions(options);
            ResetSelection();
        }

        // 普段は未選択に戻してあるので、先頭の空の項目を選んでも呼ばれない（index は必ず 1 以上）。
        private void OnValueChanged(int index)
        {
            MelodyCreateManager.Instance.LoadTemplate(_templates[index - 1]);
            ResetSelection();
        }

        /// <summary>
        /// 未選択の表示（「テンプレート」）に戻す。ドロップダウンは選択中の項目を選び直しても通知しないため、
        /// 読み込むたびに戻し、編集したあとや消したあとに同じテンプレートを読み込み直せるようにする。
        /// </summary>
        private void ResetSelection()
        {
            _dropdown.SetValueWithoutNotify(0);
            _dropdown.captionText.text = CaptionLabel.ForCurrentLanguage();
        }
    }
}
