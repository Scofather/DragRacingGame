using UnityEngine;

/// <summary>Picks the purchase service for this build and grants what it reports. DRAG_IAP (scripting
/// define, set once Unity IAP is installed) selects the real store; otherwise the editor gets a fake
/// and a player build offers nothing for real money.</summary>
public static class Purchases
{
    public static IPurchaseService Service { get; private set; }

    /// <summary>Raised after a purchase is granted and saved, e.g. one the store delivers at launch.</summary>
    public static event System.Action Granted;

    public static void Init()
    {
        if (Service != null) return;
#if DRAG_IAP
        Service = new UnityPurchaseService();
#elif UNITY_EDITOR
        Service = new FakePurchaseService();
#else
        Service = new NoPurchaseService();
#endif
        Service.Init(Grant, () => { });
    }

    private static void Grant(string productId, string transactionId, bool restoring)
    {
        var session = ProfileStore.Session;
        if (Products.Fulfill(productId, transactionId, restoring, session.Profile, session.Catalog))
        {
            ProfileStore.Save();
            Granted?.Invoke();
        }
        else
            Debug.Log("Purchase not granted (already granted, or not available yet): " + productId);
    }
}

/// <summary>A build without Unity IAP: the shop shows nothing to buy.</summary>
public sealed class NoPurchaseService : IPurchaseService
{
    public void Init(GrantPurchase grant, System.Action ready) => ready();
    public bool Ready => false;
    public string PriceText(string productId) => "";
    public void Buy(string productId, System.Action<bool> done) => done(false);
    public void Restore(System.Action<bool> done) => done(false);
}
