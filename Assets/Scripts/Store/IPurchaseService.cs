using System;

/// <summary>A store purchase to grant: the product, the store's transaction ID, and whether it came
/// from Restore Purchases (or the store replaying a purchase on start-up).</summary>
public delegate void GrantPurchase(string productId, string transactionId, bool restoring);

/// <summary>Real-money purchases. The service calls <c>grant</c> for each purchase and tells the store
/// the purchase is complete only after <c>grant</c> returns (it saves the career), so a purchase the
/// app dies in the middle of is replayed on next launch instead of lost.</summary>
public interface IPurchaseService
{
    void Init(GrantPurchase grant, Action ready);
    bool Ready { get; }
    string PriceText(string productId);   // localized, from the store; "" when unknown
    void Buy(string productId, Action<bool> done);
    void Restore(Action<bool> done);
}
