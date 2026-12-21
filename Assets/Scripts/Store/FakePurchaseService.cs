using System;
using UnityEngine;

/// <summary>Editor stand-in for the store: every purchase succeeds with a fresh transaction ID.</summary>
public sealed class FakePurchaseService : IPurchaseService
{
    private GrantPurchase grant;
    private int next;

    public void Init(GrantPurchase g, Action ready) { grant = g; ready(); }
    public bool Ready => true;
    public string PriceText(string productId) => Products.IsConsumable(productId) ? "$0.99" : "$2.99";

    public void Buy(string productId, Action<bool> done)
    {
        Debug.Log("[FakeStore] bought " + productId);
        grant(productId, "fake-" + (++next) + "-" + Time.realtimeSinceStartup, false);
        done(true);
    }

    public void Restore(Action<bool> done) { Debug.Log("[FakeStore] restore: nothing to restore"); done(true); }
}
