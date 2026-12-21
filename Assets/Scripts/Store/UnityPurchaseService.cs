#if DRAG_IAP
using System;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

/// <summary>Real purchases through Unity IAP (Google Play and the App Store). Written against Unity IAP
/// 4.x's IDetailedStoreListener; check it against the installed version's docs, since only this file
/// touches the package. ProcessPurchase grants (and saves) before returning Complete, so the store
/// re-sends any purchase the app died before saving.</summary>
public sealed class UnityPurchaseService : IPurchaseService, IDetailedStoreListener
{
    private IStoreController controller;
    private IExtensionProvider extensions;
    private GrantPurchase grant;
    private Action ready;
    private Action<bool> buyDone;
    private bool restoring;

    public bool Ready => controller != null;

    public void Init(GrantPurchase g, Action onReady)
    {
        grant = g; ready = onReady;
        var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
        foreach (string id in Products.AllIds(Catalog.Default))
            builder.AddProduct(id, Products.IsConsumable(id) ? ProductType.Consumable : ProductType.NonConsumable);
        UnityPurchasing.Initialize(this, builder);
    }

    public string PriceText(string productId)
    {
        Product p = controller?.products.WithID(productId);
        return p != null && p.availableToPurchase ? p.metadata.localizedPriceString : "";
    }

    public void Buy(string productId, Action<bool> done)
    {
        if (controller == null || buyDone != null) { done(false); return; } // one purchase at a time
        buyDone = done;
        controller.InitiatePurchase(productId);
    }

    public void Restore(Action<bool> done)
    {
        if (extensions == null) { done(false); return; }
        restoring = true;
#if UNITY_IOS
        extensions.GetExtension<IAppleExtensions>().RestoreTransactions((ok, _) => { restoring = false; done(ok); });
#else
        // Google Play replays owned non-consumables to ProcessPurchase on every start-up.
        extensions.GetExtension<IGooglePlayStoreExtensions>().RestoreTransactions((ok, _) => { restoring = false; done(ok); });
#endif
    }

    public void OnInitialized(IStoreController c, IExtensionProvider e)
    {
        controller = c; extensions = e;
        ready?.Invoke();
    }

    public void OnInitializeFailed(InitializationFailureReason error) => OnInitializeFailed(error, null);
    public void OnInitializeFailed(InitializationFailureReason error, string message)
    {
        Debug.LogWarning("IAP init failed: " + error + " " + message);
        ready?.Invoke();
    }

    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
    {
        Product p = args.purchasedProduct;
        // Google "pay later" purchases arrive unpaid first; grant only when they come back as paid.
        if (extensions != null && extensions.GetExtension<IGooglePlayStoreExtensions>().IsPurchasedProductDeferred(p))
        {
            Debug.Log("Purchase pending payment: " + p.definition.id);
            Finish(false);
            return PurchaseProcessingResult.Pending;
        }
        // A purchase arriving with no Buy in flight is a replay (start-up or restore).
        string key = Products.TransactionKey(p.transactionID, p.receipt);
        if (key == null)
        {
            Debug.LogWarning("Purchase with no transaction ID or receipt left pending: " + p.definition.id);
            Finish(false);
            return PurchaseProcessingResult.Pending;
        }
        grant(p.definition.id, key, restoring || buyDone == null);
        Finish(true);
        return PurchaseProcessingResult.Complete;
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureDescription failure)
    {
        Debug.Log("Purchase failed: " + product.definition.id + " " + failure.reason);
        Finish(false);
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
    {
        Debug.Log("Purchase failed: " + product.definition.id + " " + reason);
        Finish(false);
    }

    private void Finish(bool ok)
    {
        var done = buyDone;
        buyDone = null;
        done?.Invoke(ok);
    }
}
#endif
