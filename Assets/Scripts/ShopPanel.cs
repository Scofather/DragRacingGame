using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The real-money shop, opened from the garage. Lists what <see cref="Products.Offered"/>
/// allows now, with the store's own prices, plus Restore Purchases (an App Store requirement).</summary>
public class ShopPanel : MonoBehaviour
{
    private GarageScreen garage;
    private readonly List<GameObject> rows = new List<GameObject>();
    private Text status;
    private bool busy;   // a buy or restore is waiting for the store

    public static ShopPanel Create(GarageScreen garage)
    {
        var go = new GameObject("Shop", typeof(RectTransform));
        go.transform.SetParent(garage.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
        go.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.96f);
        var shop = go.AddComponent<ShopPanel>();
        shop.garage = garage;
        garage.MakeButton("Close", "CLOSE", new Vector2(700f, 440f), new Vector2(260f, 90f), 32,
            new Color(0.3f, 0.1f, 0.1f, 1f), shop.Close, out _, go.transform);
        garage.MakeButton("Restore", "RESTORE PURCHASES", new Vector2(-560f, 440f), new Vector2(480f, 90f), 28,
            new Color(0.14f, 0.15f, 0.19f, 1f), shop.Restore, out _, go.transform);
        garage.MakeButton("Status", "", new Vector2(0f, -470f), new Vector2(1200f, 60f), 26, Color.clear, () => { },
            out shop.status, go.transform);
        go.SetActive(false);
        return shop;
    }

    public void Open()
    {
        gameObject.SetActive(true);
        status.text = "";
        Rebuild();
    }

    private void Close()
    {
        gameObject.SetActive(false);
        garage.Refresh();
    }

    private void Rebuild()
    {
        foreach (var r in rows) Destroy(r);
        rows.Clear();
        var session = ProfileStore.Session;
        float y = 320f;
        foreach (string id in Products.Offered(session.Profile, session.Catalog))
        {
            string price = Purchases.Service.PriceText(id);
            if (string.IsNullOrEmpty(price)) continue; // not set up in the store (yet)
            string product = id;
            var row = garage.MakeButton("Buy_" + id, Describe(id, session.Catalog) + "     " + price,
                new Vector2(0f, y), new Vector2(1100f, 86f), 30, new Color(0.1f, 0.45f, 0.15f, 1f),
                () => Buy(product), out _, transform).gameObject;
            rows.Add(row);
            y -= 100f;
        }
        if (rows.Count == 0) status.text = "THE SHOP IS NOT AVAILABLE RIGHT NOW";
    }

    private void Buy(string productId)
    {
        if (busy) return;
        busy = true;
        status.text = "...";
        Purchases.Service.Buy(productId, ok =>
        {
            busy = false;
            if (this == null) return; // the scene reloaded while the store was open
            status.text = ok ? "THANK YOU!" : "PURCHASE NOT COMPLETED";
            Rebuild();
        });
    }

    private void Restore()
    {
        if (busy) return;
        busy = true;
        status.text = "...";
        Purchases.Service.Restore(ok =>
        {
            busy = false;
            if (this == null) return;
            status.text = ok ? "PURCHASES RESTORED" : "COULD NOT RESTORE RIGHT NOW";
            Rebuild();
        });
    }

    private static string Describe(string id, Catalog c)
    {
        switch (id)
        {
            case Products.RemoveAds:   return "REMOVE ADS";
            case Products.CashSmall:   return "$" + Products.CashSmallAmount.ToString("N0") + " CASH";
            case Products.CashMedium:  return "$" + Products.CashMediumAmount.ToString("N0") + " CASH";
            case Products.CashLarge:   return "$" + Products.CashLargeAmount.ToString("N0") + " CASH";
            case Products.StarterPack:
                foreach (CarSpec car in c.Cars)
                    if (car.Tier == 1)
                        return "STARTER PACK:  $" + Products.StarterPackCash.ToString("N0") + " + " + car.Name.ToUpperInvariant();
                return "STARTER PACK";
            default:
                string carId = id.Substring(Products.CarPrefix.Length);
                return c.HasCar(carId) ? c.Car(carId).Name.ToUpperInvariant() : id;
        }
    }
}
