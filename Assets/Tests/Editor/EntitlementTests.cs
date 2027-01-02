using Assets.Scripts.Domain.ValueObjects;
using NUnit.Framework;
using System;
using System.Threading;

/// <summary>
/// 購読の期限による判定と、価格の表示を確かめる。
/// </summary>
public sealed class EntitlementTests
{
    private static bool IsAllowed(Entitlement entitlement)
    {
        bool isAllowed = false;
        entitlement.Gate(onAllowed: () => isAllowed = true, onDenied: () => isAllowed = false);
        return isAllowed;
    }

    [Test]
    public void 期限の前なら使え過ぎていれば使えない()
    {
        Assert.IsTrue(IsAllowed(Entitlement.PremiumUntil(DateTimeOffset.UtcNow.AddDays(1))));
        Assert.IsFalse(IsAllowed(Entitlement.PremiumUntil(DateTimeOffset.UtcNow.AddDays(-1))));
        Assert.IsFalse(IsAllowed(Entitlement.Free));
    }

    [Test]
    public void 確かめたあとで期限を過ぎてもそのまま使える()
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMilliseconds(200);
        var entitlement = Entitlement.PremiumUntil(expiresAt);
        Assert.IsTrue(IsAllowed(entitlement));

        SpinWait.SpinUntil(() => DateTimeOffset.UtcNow > expiresAt);

        Assert.IsTrue(IsAllowed(entitlement), "起動中は使える");
        Assert.IsFalse(IsAllowed(Entitlement.PremiumUntil(expiresAt)), "次の起動では使えない");
    }

    [Test]
    public void 価格を取得できなければ横線を表示する()
    {
        Assert.AreEqual("--", PlanPrices.Unavailable.PriceOf(SubscriptionPlan.Monthly));
        Assert.AreEqual("--", PlanPrices.Unavailable.PriceOf(SubscriptionPlan.Yearly));
    }

    [Test]
    public void プランごとの価格を表示する()
    {
        var prices = new PlanPrices("月", "年");

        Assert.AreEqual("月", prices.PriceOf(SubscriptionPlan.Monthly));
        Assert.AreEqual("年", prices.PriceOf(SubscriptionPlan.Yearly));
    }
}
