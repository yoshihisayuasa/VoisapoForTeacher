using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.ValueObjects;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityScreenNavigator.Runtime.Core.Modal;

namespace Assets.Scripts.UI.Modal
{
    /// <summary>
    /// プレミアム機能の購入案内モーダル。ロックされた操作をしたときに開く。
    /// 月額・年額それぞれの購入ボタンを直接押して購入する。
    /// 価格はストアから取得して表示する（ハードコードしない）。
    /// 自動更新される旨・解約方法・トライアル条件の文言はプレハブ側のテキストが持つ（Apple 審査要件）。
    /// </summary>
    public sealed class PremiumPurchaseModalUI : MonoBehaviour
    {
        private const string ResourcePath =
            "Prefab/UnityScreenNavigator/Modal/pfb_ui_modal_premium_purchase";

        // 開いているかを見分けるため、開くたびに同じ ID を付ける。
        private const string ModalId = "PremiumPurchase";

        // 支払いが済んだあとの確認だけに失敗したときにも出るため、買い直しではなく復元へ案内する。
        private static readonly LocalizedMessage PurchaseFailedBody = new(
            japanese: "購入を確認できませんでした。インターネット接続を確認してください。\nお支払いが済んでいる場合は、「Restore Purchase」を押してください。",
            english: "We couldn't confirm your purchase. Please check your internet connection.\nIf you have already paid, please press \"Restore Purchase\".");

        private static readonly LocalizedMessage RestoreFailedBody = new(
            japanese: "購入を復元できませんでした。インターネット接続を確認して、もう一度お試しください。",
            english: "We couldn't restore your purchase. Please check your internet connection and try again.");

        private static readonly LocalizedMessage NothingToRestoreBody = new(
            japanese: "復元できる購入がありませんでした。",
            english: "There are no purchases to restore.");

        [SerializeField] private TMP_Text _monthlyPriceText;
        [SerializeField] private TMP_Text _yearlyPriceText;
        [SerializeField] private Button _monthlyPurchaseButton;
        [SerializeField] private Button _yearlyPurchaseButton;
        [SerializeField] private Button _restoreButton;
        [SerializeField] private Button _closeButton;

        /// <summary>
        /// 購入案内を開く。すでに開いているときや、モーダルの開閉の途中では何もしない。
        /// ショートカットキーはモーダルの表示中も効くため、ここで防がないと押した回数だけ重なる。
        /// </summary>
        public static void Show()
        {
            var container = ModalContainer.Find("ModalContainer");
            if (container.IsInTransition || container.Modals.ContainsKey(ModalId))
            {
                return;
            }
            container.Push(ResourcePath, true, ModalId);
        }

        private void Start()
        {
            _monthlyPurchaseButton.onClick.AddListener(() => PurchaseAsync(SubscriptionPlan.Monthly).Forget());
            _yearlyPurchaseButton.onClick.AddListener(() => PurchaseAsync(SubscriptionPlan.Yearly).Forget());
            _restoreButton.onClick.AddListener(() => RestoreAsync().Forget());
            _closeButton.onClick.AddListener(Close);

            ShowPricesAsync().Forget();
        }

        // 待っている間に画面を閉じられたら、破棄済みの部品に触らないよう、画面側の待ちだけをやめる。
        // 購入や復元そのものは続き、結果は EntitlementManager に反映される。

        private async UniTaskVoid ShowPricesAsync()
        {
            var prices = await EntitlementManager.Instance.GetPlanPricesAsync()
                .AttachExternalCancellation(destroyCancellationToken);

            _monthlyPriceText.text = prices.PriceOf(SubscriptionPlan.Monthly);
            _yearlyPriceText.text = prices.PriceOf(SubscriptionPlan.Yearly);
        }

        private async UniTaskVoid PurchaseAsync(SubscriptionPlan plan)
        {
            SetBusy(true);
            var result = await EntitlementManager.Instance.PurchaseAsync(plan)
                .AttachExternalCancellation(destroyCancellationToken);
            SetBusy(false);
            ShowOutcome(result, whenNotPremium: PurchaseFailedBody, whenUnavailable: PurchaseFailedBody);
        }

        private async UniTaskVoid RestoreAsync()
        {
            SetBusy(true);
            var result = await EntitlementManager.Instance.RestoreAsync()
                .AttachExternalCancellation(destroyCancellationToken);
            SetBusy(false);
            ShowOutcome(result, whenNotPremium: NothingToRestoreBody, whenUnavailable: RestoreFailedBody);
        }

        /// <summary>ストアのダイアログ中に購入・復元を重ねて起動させない。</summary>
        private void SetBusy(bool busy)
        {
            _monthlyPurchaseButton.interactable = !busy;
            _yearlyPurchaseButton.interactable = !busy;
            _restoreButton.interactable = !busy;
        }

        /// <summary>
        /// 購読が有効になったら閉じる。ならなかったら購入案内を残したまま、理由を知らせる。
        /// 利用者が自分で取りやめたときは、何も出さない。
        /// </summary>
        private void ShowOutcome(EntitlementResult result, LocalizedMessage whenNotPremium, LocalizedMessage whenUnavailable)
        {
            result.Apply(
                onFetched: entitlement => entitlement.Describe(
                    onFree: () => ConfirmModalUI.Show(whenNotPremium.ForCurrentLanguage()),
                    onPremium: _ => Close()),
                onUnavailable: () => ConfirmModalUI.Show(whenUnavailable.ForCurrentLanguage()),
                onDismissed: () => { });
        }

        private void Close()
        {
            ModalContainer.Of(transform).Pop(true);
        }
    }
}
