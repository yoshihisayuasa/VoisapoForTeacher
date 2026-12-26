using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.Infrastructure;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// アプリ全体の課金状態の保持者。
    /// 起動時はキャッシュで即座に初期化し、ストア照会の結果で上書きする。
    /// 購入・復元の結果もここへ流れるため、購読している UI はその場で解錠される。
    /// </summary>
    public sealed class EntitlementManager
    {
        public static EntitlementManager Instance { get; } = new EntitlementManager();

        private readonly ReactiveProperty<Entitlement> _current = new(Entitlement.Free);
        public ReadOnlyReactiveProperty<Entitlement> Current => _current;

        private IPurchaseGateway _gateway;

        private EntitlementManager()
        {
        }

        /// <summary>起動時に composition root から一度だけ呼ぶ。</summary>
        public async UniTask InitializeAsync(IPurchaseGateway gateway)
        {
            _gateway = gateway;

            // オフライン起動でもすぐ操作できるよう、まずキャッシュで初期化する。
            _current.Value = EntitlementCache.Load();

            Reflect(await _gateway.FetchEntitlementAsync());
        }

        /// <summary>購入し、結果を課金状態へ反映する。画面で結果を知らせられるよう、結果も返す。</summary>
        public async UniTask<EntitlementResult> PurchaseAsync(SubscriptionPlan plan)
        {
            var result = await _gateway.PurchaseAsync(plan);
            Reflect(result);
            return result;
        }

        /// <summary>購入を復元し、結果を課金状態へ反映する。画面で結果を知らせられるよう、結果も返す。</summary>
        public async UniTask<EntitlementResult> RestoreAsync()
        {
            var result = await _gateway.RestoreAsync();
            Reflect(result);
            return result;
        }

        public UniTask<PlanPrices> GetPlanPricesAsync()
        {
            return _gateway.GetPlanPricesAsync();
        }

        private void Reflect(EntitlementResult result)
        {
            result.Apply(
                onFetched: Apply,
                onUnavailable: KeepCached,
                onDismissed: () => { });
        }

        private void Apply(Entitlement entitlement)
        {
            _current.Value = entitlement;
            EntitlementCache.Save(entitlement);
        }

        /// <summary>
        /// ストアへ届かなかった場合。Free へ落とさずキャッシュの状態を維持する
        /// （キャッシュの期限が切れていれば、読み込んだ時点でプレミアムとして働かない）。
        /// </summary>
        private void KeepCached()
        {
            Debug.LogWarning("[Entitlement] ストアへ照会できませんでした。キャッシュした状態を継続します。");
        }
    }
}
