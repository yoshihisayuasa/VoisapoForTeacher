using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.StaticValues;
using Assets.Scripts.UI.Modal;
using UnityEngine;

namespace Assets.Scripts.UI.MelodyUI
{
    /// <summary>
    /// メロディ作成シーンへ遷移するボタン。作成シーンへの入口をここで一括してゲートする。
    /// </summary>
    public sealed class NewMelodyButton : MonoBehaviour
    {
        private static readonly LocalizedMessage ListFullBody = new(
            japanese: $"メロディは{MelodyListRules.MaxMelodies}個まで保存できます。新しく作るには、使わないメロディを削除してください。",
            english: $"You can save up to {MelodyListRules.MaxMelodies} melodies. To create a new one, please delete a melody you no longer use.");

        [SerializeField] private string _melodyCreateSceneName = "MelodyCreate";
        [SerializeField] private PremiumGateButton _gate;

        private void Start()
        {
            _gate.Bind(new FeatureGate(), OnClicked);
        }

        private void OnClicked()
        {
            // 作り終えてから保存を断ると作業が無駄になるため、作成画面へ移る前に確かめる。
            MelodyManager.Instance.GateAdd(
                onAllowed: () => MelodyManager.Instance.NavigateToMelodyCreate(_melodyCreateSceneName),
                onFull: () => ConfirmModalUI.Show(ListFullBody.ForCurrentLanguage()));
        }
    }
}
