// Mac ビルドでだけ使うが、Editor でもコンパイルして壊れたらすぐ気づけるようにする
// （Editor では PurchaseGatewayFactory がフェイクを返すので、生成はされない）。
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.ValueObjects;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
// Unity IAP にも Entitlement という型があるため、課金状態はドメインのものを指す。
using Entitlement = Assets.Scripts.Domain.ValueObjects.Entitlement;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// Mac App Store の自動更新サブスクリプション。Unity IAP 5（StoreKit 2）のラッパー。
    /// 購読の有効期限は、ストアから取得した取引の購読情報から読む。
    /// </summary>
    public sealed class MacAppStorePurchaseGateway : IPurchaseGateway
    {
        // App Store Connect で登録したサブスクリプションの Product ID に差し替えること。
        private const string MonthlyProductId = "getsugaku1900";
        private const string YearlyProductId = "nengaku_jpy14900";

        private readonly StoreController _store = UnityIAPServices.StoreController();

        private UniTaskCompletionSource _productsFetch;
        private UniTaskCompletionSource<EntitlementResult> _purchasesFetch;
        private UniTaskCompletionSource<EntitlementResult> _purchase;

        public MacAppStorePurchaseGateway()
        {
            // 接続できないときに待ち続けず、すぐ失敗させる。やり直しは次の呼び出しで行う（EnsureReadyAsync）。
            _store.SetStoreReconnectionRetryPolicyOnDisconnection(null);

            _store.OnStoreConnected += OnStoreConnected;
            _store.OnStoreDisconnected += OnStoreDisconnected;
            _store.OnProductsFetched += OnProductsFetched;
            _store.OnProductsFetchFailed += OnProductsFetchFailed;
            _store.OnPurchasesFetched += OnPurchasesFetched;
            _store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            _store.OnPurchasePending += OnPurchasePending;
            _store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            _store.OnPurchaseFailed += OnPurchaseFailed;
            _store.OnPurchaseDeferred += OnPurchaseDeferred;
        }

        public async UniTask<EntitlementResult> FetchEntitlementAsync()
        {
            if (!await EnsureReadyAsync())
            {
                return EntitlementResult.Unavailable;
            }
            return await FetchPurchasesAsync();
        }

        public async UniTask<EntitlementResult> PurchaseAsync(SubscriptionPlan plan)
        {
            if (!await EnsureReadyAsync())
            {
                return EntitlementResult.Unavailable;
            }
            return await PurchaseProductAsync(ProductIdOf(plan));
        }

        /// <summary>
        /// StoreKit の購入復元。Apple の審査要件のため、ユーザー操作から必ず呼べるようにしておく。
        /// </summary>
        public async UniTask<EntitlementResult> RestoreAsync()
        {
            if (!await EnsureReadyAsync())
            {
                return EntitlementResult.Unavailable;
            }
            if (!await RestoreTransactionsAsync())
            {
                return EntitlementResult.Unavailable;
            }
            return await FetchPurchasesAsync();
        }

        public async UniTask<PlanPrices> GetPlanPricesAsync()
        {
            if (!await EnsureReadyAsync())
            {
                return PlanPrices.Unavailable;
            }

            return new PlanPrices(
                LocalizedPriceOf(MonthlyProductId),
                LocalizedPriceOf(YearlyProductId));
        }

        // ── 接続と商品情報 ──────────────────────────────────────────

        /// <summary>
        /// ストアへの接続と商品情報がそろっているかを確かめ、足りなければその場で取り直す。
        /// 起動時にオフラインだった・途中で接続が切れた場合も、ネットが戻れば次の呼び出しから使えるようになる。
        /// 商品情報が無いまま取引を取ると、取引がサブスクリプションだと分からず期限を読めない（Free に見えてしまう）ため、
        /// 商品情報がそろわなければ照会もしない。
        /// </summary>
        private async UniTask<bool> EnsureReadyAsync()
        {
            if (!await EnsureConnectedAsync())
            {
                return false;
            }
            if (!HasProducts())
            {
                await FetchProductsAsync();
            }
            return HasProducts();
        }

        private async UniTask<bool> EnsureConnectedAsync()
        {
            // 接続中に呼び直すと接続をやり直してしまうため、切れているときだけ接続する。
            // 接続の途中で重ねて呼ばれた場合は、Unity IAP が同じ接続の完了を返す。
            if (_store.GetConnectionState() != ConnectionState.Connected)
            {
                await _store.Connect();
            }
            return _store.GetConnectionState() == ConnectionState.Connected;
        }

        private bool HasProducts()
        {
            return _store.GetProductById(MonthlyProductId) != null
                && _store.GetProductById(YearlyProductId) != null;
        }

        /// <summary>
        /// 商品情報を取り直す。取得中に重ねて呼ばれたら（価格の表示と購入が重なったなど）、同じ取得の完了を待つ。
        /// </summary>
        private UniTask FetchProductsAsync()
        {
            if (_productsFetch != null)
            {
                return _productsFetch.Task;
            }

            // 未接続だと取得の中から失敗が同期的に返り、フィールドは空に戻る。そのためローカルで持つ。
            var productsFetch = new UniTaskCompletionSource();
            _productsFetch = productsFetch;
            _store.FetchProductsWithNoRetries(new List<ProductDefinition>
            {
                new(MonthlyProductId, ProductType.Subscription),
                new(YearlyProductId, ProductType.Subscription),
            });
            return productsFetch.Task;
        }

        private void CompleteProductsFetch()
        {
            var productsFetch = _productsFetch;
            _productsFetch = null;
            productsFetch?.TrySetResult();
        }

        // ── 購読状態の照会 ──────────────────────────────────────────

        /// <summary>
        /// ストアから取引を取り直し、購読状態を返す。照会中に重ねて呼ばれたら、その結果を共有する。
        /// </summary>
        private UniTask<EntitlementResult> FetchPurchasesAsync()
        {
            if (_purchasesFetch != null)
            {
                return _purchasesFetch.Task;
            }

            // 未接続だと FetchPurchases の中から失敗が同期的に返り、フィールドは空に戻る。そのためローカルで持つ。
            var purchasesFetch = new UniTaskCompletionSource<EntitlementResult>();
            _purchasesFetch = purchasesFetch;
            _store.FetchPurchases();
            return purchasesFetch.Task;
        }

        private void CompletePurchasesFetch(EntitlementResult result)
        {
            var purchasesFetch = _purchasesFetch;
            _purchasesFetch = null;
            purchasesFetch?.TrySetResult(result);
        }

        /// <summary>
        /// 月額／年額のうち最も遅い期限を採用する。プラン変更の直後は
        /// 両方の取引が一時的に残りうるため。承認待ち（Deferred）の取引は支払いが済んでいないので数えない。
        /// </summary>
        private static Entitlement LatestEntitlementOf(Orders orders)
        {
            var latest = DateTimeOffset.MinValue;
            foreach (var order in orders.ConfirmedOrders)
            {
                latest = Later(latest, ExpirationOf(order));
            }
            // 支払い済みで、まだ完了処理をしていない取引。OnPurchasePending で完了させる。
            foreach (var order in orders.PendingOrders)
            {
                latest = Later(latest, ExpirationOf(order));
            }

            return latest == DateTimeOffset.MinValue
                ? Entitlement.Free
                : Entitlement.PremiumUntil(latest);
        }

        private static DateTimeOffset ExpirationOf(Order order)
        {
            var latest = DateTimeOffset.MinValue;
            foreach (var product in order.Info.PurchasedProductInfo)
            {
                latest = Later(latest, ExpirationOf(product));
            }
            return latest;
        }

        private static DateTimeOffset ExpirationOf(IPurchasedProductInfo product)
        {
            if (product.productId != MonthlyProductId && product.productId != YearlyProductId)
            {
                return DateTimeOffset.MinValue;
            }

            var subscription = product.subscriptionInfo;
            if (subscription == null)
            {
                return DateTimeOffset.MinValue;
            }

            // 返金などで Apple が取り消した取引は、期限が残っていても使わせない。
            if (subscription.GetCancelDate() != DateTime.MinValue)
            {
                return DateTimeOffset.MinValue;
            }

            // 期限は Unity IAP が UTC で返す。期限が無い（取れない）ときは DateTime.MinValue。
            var expiresAt = subscription.GetExpireDate();
            if (expiresAt == DateTime.MinValue)
            {
                return DateTimeOffset.MinValue;
            }
            return new DateTimeOffset(DateTime.SpecifyKind(expiresAt, DateTimeKind.Utc));
        }

        private static DateTimeOffset Later(DateTimeOffset a, DateTimeOffset b)
        {
            return a > b ? a : b;
        }

        // ── 購入・復元 ──────────────────────────────────────────────

        private UniTask<EntitlementResult> PurchaseProductAsync(string productId)
        {
            // 商品が見つからないと PurchaseProduct の中から失敗が同期的に返るため、ローカルで持つ。
            var purchase = new UniTaskCompletionSource<EntitlementResult>();
            _purchase = purchase;
            _store.PurchaseProduct(productId);
            return purchase.Task;
        }

        private void CompletePurchase(EntitlementResult result)
        {
            var purchase = _purchase;
            _purchase = null;
            purchase?.TrySetResult(result);
        }

        /// <summary>
        /// 購入した取引を含めて、ストアの購読状態を取り直してから購入を終える。
        /// 購入中でなければ（自動更新などの取引が届いたとき）何もしない。
        /// </summary>
        private async UniTaskVoid CompletePurchaseWithLatestAsync()
        {
            var purchase = _purchase;
            _purchase = null;
            if (purchase == null)
            {
                return;
            }
            purchase.TrySetResult(await FetchPurchasesAsync());
        }

        private UniTask<bool> RestoreTransactionsAsync()
        {
            var restoration = new UniTaskCompletionSource<bool>();
            _store.RestoreTransactions((success, error) =>
            {
                if (!success)
                {
                    Debug.LogWarning($"[Entitlement] 購入の復元に失敗: {error}");
                }
                restoration.TrySetResult(success);
            });
            return restoration.Task;
        }

        private string LocalizedPriceOf(string productId)
        {
            return _store.GetProductById(productId)?.metadata.localizedPriceString;
        }

        private static string ProductIdOf(SubscriptionPlan plan)
        {
            return plan.Choose(MonthlyProductId, YearlyProductId);
        }

        // ── StoreController のイベント ─────────────────────────────

        private void OnStoreConnected()
        {
            Debug.Log("[Entitlement] App Store に接続しました");
        }

        private void OnStoreDisconnected(StoreConnectionFailureDescription failure)
        {
            Debug.LogWarning($"[Entitlement] App Store に接続できません: {failure.Message}");
        }

        private void OnProductsFetched(List<Product> products)
        {
            CompleteProductsFetch();
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            Debug.LogWarning($"[Entitlement] 商品情報の取得に失敗: {failure.FailureReason}");
            CompleteProductsFetch();
        }

        private void OnPurchasesFetched(Orders orders)
        {
            CompletePurchasesFetch(EntitlementResult.Fetched(LatestEntitlementOf(orders)));
        }

        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            Debug.LogWarning($"[Entitlement] 購入履歴の取得に失敗: {failure.FailureReason} {failure.Message}");
            CompletePurchasesFetch(EntitlementResult.Unavailable);
        }

        /// <summary>
        /// 支払いが済んだ取引は、購入中かどうかに関わらず完了させる（自動更新や前回の起動で終わらなかった取引も来る）。
        /// 完了させないと、ストアが同じ取引を何度も送ってくる。
        /// </summary>
        private void OnPurchasePending(PendingOrder order)
        {
            _store.ConfirmPurchase(order);
        }

        private void OnPurchaseConfirmed(Order order)
        {
            // 完了処理に失敗したときも、このイベントに FailedOrder として届く（Unity IAP の仕様）。
            if (order is FailedOrder failed)
            {
                Debug.LogWarning($"[Entitlement] 購入の完了処理に失敗: {failed.FailureReason} {failed.Details}");
                CompletePurchase(EntitlementResult.Unavailable);
                return;
            }
            CompletePurchaseWithLatestAsync().Forget();
        }

        private void OnPurchaseFailed(FailedOrder order)
        {
            Debug.LogWarning($"[Entitlement] 購入に失敗: {order.FailureReason} {order.Details}");
            CompletePurchase(order.FailureReason == PurchaseFailureReason.UserCancelled
                ? EntitlementResult.Dismissed
                : EntitlementResult.Unavailable);
        }

        /// <summary>
        /// 保護者の承認待ち（ファミリー共有の「承認と購入のリクエスト」）。承認されると OnPurchasePending から届く。
        /// それまで購入画面を待たせないよう、いったん取りやめと同じ扱いで返す。
        /// </summary>
        private void OnPurchaseDeferred(DeferredOrder order)
        {
            Debug.Log("[Entitlement] 購入が承認待ちになりました");
            CompletePurchase(EntitlementResult.Dismissed);
        }
    }
}
#endif
