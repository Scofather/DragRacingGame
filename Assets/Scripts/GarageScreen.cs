using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The between-races screen: the car and its upgrades, the rival ladder, the car shop and the
/// race options. Built in code at runtime (like the game's other late-added UI) on a 1920x1080 canvas.</summary>
public class GarageScreen : MonoBehaviour
{
    private static readonly Color PanelBG   = new Color(0.02f, 0.02f, 0.04f, 0.94f);
    private static readonly Color ButtonBG  = new Color(0.14f, 0.15f, 0.19f, 1f);
    private static readonly Color BuyBG     = new Color(0.1f, 0.45f, 0.15f, 1f);
    private static readonly Color Accent    = new Color(1f, 0.45f, 0f, 1f);
    private static readonly Color Muted     = new Color(0.6f, 0.6f, 0.6f, 1f);
    private static readonly string[] UpgradeNames = { "ENGINE", "TURBO", "TYRES", "GEARBOX", "NITRO" };

    private GameManager game;
    private Font font;
    private CareerSession career;
    private int rivalIndex;
    private int saleIndex; // which of career.CarsForSale() the shop row shows

    private Text carNameText, cashText, rivalTitleText, rivalNameText, rivalInfoText, shopText;
    private Text gearboxText, launchText, carSwitchText;
    private readonly Text[] upgradeBars = new Text[5];
    private readonly Text[] upgradePrices = new Text[5];
    private readonly Button[] upgradeButtons = new Button[5];
    private Button shopButton, shopNextButton;
    private Text shopButtonText;
    private ShopPanel shop;
    private GameObject shopOpenButton;

    /// <summary>Extra rows other features add under the race options (e.g. a rewarded-ad offer).</summary>
    public RectTransform ExtrasRoot { get; private set; }

    public static GarageScreen Create(Canvas canvas, Font font, GameManager game)
    {
        var go = new GameObject("Garage", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
        go.AddComponent<Image>().color = PanelBG;
        var screen = go.AddComponent<GarageScreen>();
        screen.Build(font, game);
        return screen;
    }

    public void Show()
    {
        career = ProfileStore.Session;
        rivalIndex = career.NextRivalIndex;
        saleIndex = career.SuggestedCarIndex();
        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide() => gameObject.SetActive(false);

    private void Build(Font f, GameManager g)
    {
        font = f; game = g;

        // Left: the car.
        carNameText = MakeText("CarName", "", new Vector2(-480f, 420f), new Vector2(800f, 80f), 60, Color.white);
        cashText    = MakeText("Cash", "", new Vector2(-480f, 350f), new Vector2(800f, 50f), 36, Accent);
        for (int i = 0; i < 5; i++)
        {
            int kind = i;
            float y = 250f - i * 95f;
            MakeText("Up" + i, UpgradeNames[i], new Vector2(-760f, y), new Vector2(220f, 60f), 30, Color.white, TextAnchor.MiddleLeft);
            upgradeBars[i] = MakeText("Bar" + i, "", new Vector2(-480f, y), new Vector2(300f, 60f), 34, Accent);
            upgradeButtons[i] = MakeButton("Buy" + i, "", new Vector2(-170f, y), new Vector2(240f, 80f), 30, BuyBG,
                () => BuyUpgrade((UpgradeKind)kind), out upgradePrices[i]);
        }
        MakeButton("CarPrev", "\u25C0", new Vector2(-760f, -260f), new Vector2(100f, 80f), 34, ButtonBG, () => SwitchCar(-1), out _);
        carSwitchText = MakeText("CarSwitch", "", new Vector2(-480f, -260f), new Vector2(420f, 80f), 26, Muted);
        MakeButton("CarNext", "\u25B6", new Vector2(-200f, -260f), new Vector2(100f, 80f), 34, ButtonBG, () => SwitchCar(1), out _);

        // Right: the rival, the shop and the race.
        rivalTitleText = MakeText("RivalTitle", "", new Vector2(480f, 430f), new Vector2(800f, 40f), 26, Muted);
        MakeButton("RivalPrev", "\u25C0", new Vector2(130f, 360f), new Vector2(100f, 80f), 34, ButtonBG, () => PickRival(-1), out _);
        rivalNameText = MakeText("RivalName", "", new Vector2(480f, 360f), new Vector2(560f, 80f), 52, Color.white);
        MakeButton("RivalNext", "\u25B6", new Vector2(830f, 360f), new Vector2(100f, 80f), 34, ButtonBG, () => PickRival(1), out _);
        rivalInfoText = MakeText("RivalInfo", "", new Vector2(480f, 280f), new Vector2(800f, 60f), 28, Accent);

        shopNextButton = MakeButton("ShopNext", "\u25B6", new Vector2(90f, 170f), new Vector2(80f, 80f), 34, ButtonBG, ShowNextCarForSale, out _);
        shopText = MakeText("Shop", "", new Vector2(380f, 170f), new Vector2(480f, 80f), 26, Color.white, TextAnchor.MiddleLeft);
        shopButton = MakeButton("ShopBuy", "", new Vector2(760f, 170f), new Vector2(240f, 80f), 30, BuyBG, BuyShownCar, out shopButtonText);

        MakeButton("Gearbox", "", new Vector2(300f, 50f), new Vector2(340f, 80f), 28, ButtonBG, () => { game.CycleGearbox(); Refresh(); }, out gearboxText);
        MakeButton("Launch", "", new Vector2(660f, 50f), new Vector2(340f, 80f), 28, ButtonBG, () => { game.CycleLaunchRPM(); Refresh(); }, out launchText);

        var extras = new GameObject("Extras", typeof(RectTransform));
        extras.transform.SetParent(transform, false);
        ExtrasRoot = (RectTransform)extras.transform;
        ExtrasRoot.anchorMin = ExtrasRoot.anchorMax = new Vector2(0.5f, 0.5f);
        ExtrasRoot.anchoredPosition = new Vector2(480f, -90f);
        ExtrasRoot.sizeDelta = new Vector2(720f, 100f);

        shopOpenButton = MakeButton("OpenShop", "SHOP", new Vector2(-480f, -400f), new Vector2(400f, 90f), 34,
            new Color(0.55f, 0.35f, 0.05f, 1f), () => shop.Open(), out _).gameObject;
        shop = ShopPanel.Create(this);

        MakeButton("Race", "RACE", new Vector2(480f, -300f), new Vector2(560f, 150f), 64, new Color(0.1f, 0.6f, 0.15f, 1f),
            () => game.StartCareerRace(rivalIndex), out _);
    }

    // Purchases the store delivers late (e.g. at launch) show up without leaving the garage.
    private void Awake() => Purchases.Granted += Refresh;
    private void OnDestroy() => Purchases.Granted -= Refresh;

    public void Refresh()
    {
        if (career == null) return;
        PlayerProfile p = career.Profile;
        CarSpec car = career.CurrentCar;
        int[] levels = p.LevelsFor(car.Id);

        carNameText.text = car.Name.ToUpperInvariant();
        cashText.text = "CASH  $" + p.Cash.ToString("N0");
        for (int i = 0; i < 5; i++)
        {
            int lv = levels[i];
            upgradeBars[i].text = new string('\u25A0', lv) + new string('\u25A1', Tuning.MaxLevel - lv);
            if (lv >= Tuning.MaxLevel)
            {
                upgradePrices[i].text = "MAX";
                SetEnabled(upgradeButtons[i], false);
            }
            else
            {
                int cost = Tuning.UpgradeCost(car.Tier, lv + 1);
                upgradePrices[i].text = "$" + cost.ToString("N0");
                SetEnabled(upgradeButtons[i], p.Cash >= cost);
            }
        }
        carSwitchText.text = p.OwnedCars.Count > 1 ? "SWITCH CAR" : "";

        RivalSpec rival = career.RivalAt(rivalIndex);
        bool isNext = rivalIndex == career.NextRivalIndex && p.LadderIndex < career.Catalog.Rivals.Count;
        rivalTitleText.text = rival.IsBoss ? "BOSS" : isNext ? "NEXT RIVAL" : "REMATCH";
        rivalTitleText.color = rival.IsBoss ? Accent : Muted;
        rivalNameText.text = rival.Name.ToUpperInvariant();
        float best = PlayerPrefs.GetFloat(GameManager.RivalBestKey(rival), 0f);
        rivalInfoText.text = string.Format("WIN ${0:N0}   •   {1}", rival.WinReward,
            best > 0f ? "BEST " + best.ToString("F2") + "s" : "NEVER RACED");

        CarSpec next = CarForSale(out int forSale);
        shopButton.gameObject.SetActive(next != null);
        shopNextButton.gameObject.SetActive(forSale > 1);
        if (next == null)
        {
            shopText.text = "ALL CARS OWNED";
        }
        else if (!career.CarUnlocked(next))
        {
            shopText.text = next.Name.ToUpperInvariant() + "\nBEAT " + BossBefore(next).Name.ToUpperInvariant(); // the button says LOCKED
            shopButtonText.text = "LOCKED";
            SetEnabled(shopButton, false);
        }
        else
        {
            shopText.text = next.Name.ToUpperInvariant();
            shopButtonText.text = "$" + next.Price.ToString("N0");
            SetEnabled(shopButton, p.Cash >= next.Price);
        }

        shopOpenButton.SetActive(Purchases.Service != null && Purchases.Service.Ready);
        gearboxText.text = "GEARBOX:  " + game.GearboxLabel;
        launchText.text  = "LAUNCH:  " + game.LaunchLabel;
    }

    private void BuyUpgrade(UpgradeKind kind)
    {
        if (career.Profile.TryBuyUpgrade(kind, career.CurrentCar)) ProfileStore.Save();
        Refresh();
    }

    private void BuyShownCar()
    {
        CarSpec shown = CarForSale(out _);
        if (shown != null && career.Profile.TryBuyCar(shown, career.CarUnlocked(shown)))
        {
            ProfileStore.Save();
            saleIndex = career.SuggestedCarIndex();
        }
        Refresh();
    }

    private void ShowNextCarForSale()
    {
        saleIndex++;
        Refresh();
    }

    private void SwitchCar(int step)
    {
        var owned = career.Profile.OwnedCars;
        int i = owned.IndexOf(career.Profile.CurrentCarId);
        career.Profile.TrySelectCar(owned[(i + step + owned.Count) % owned.Count]);
        ProfileStore.Save();
        Refresh();
    }

    private void PickRival(int step)
    {
        int count = career.NextRivalIndex + 1;
        rivalIndex = (rivalIndex + step + count) % count;
        Refresh();
    }

    // The list shrinks when a car is bought here or in the store, so the index wraps on every read.
    private CarSpec CarForSale(out int count)
    {
        List<CarSpec> cars = career.CarsForSale();
        count = cars.Count;
        if (count == 0) return null;
        saleIndex %= count;
        return cars[saleIndex];
    }

    private RivalSpec BossBefore(CarSpec car) => career.Catalog.Rivals[car.Tier * Catalog.RivalsPerTier - 1];

    private static void SetEnabled(Button b, bool on) => b.interactable = on;

    private Text MakeText(string name, string text, Vector2 pos, Vector2 size, int fontSize, Color color,
                          TextAnchor align = TextAnchor.MiddleCenter)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.AddComponent<Text>();
        t.text = text; t.font = font; t.fontSize = fontSize; t.color = color; t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    public Button MakeButton(string name, string label, Vector2 pos, Vector2 size, int fontSize, Color bg,
                             Action onClick, out Text labelText, Transform parent = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent != null ? parent : transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.AddComponent<Image>().color = bg;
        var b = go.AddComponent<Button>();
        var colors = b.colors;
        colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.6f); // greys out unaffordable buys
        b.colors = colors;
        b.onClick.AddListener(() => onClick());
        var lbl = new GameObject("Label", typeof(RectTransform));
        lbl.transform.SetParent(go.transform, false);
        var lrt = (RectTransform)lbl.transform;
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.sizeDelta = Vector2.zero;
        labelText = lbl.AddComponent<Text>();
        labelText.text = label; labelText.font = font; labelText.fontSize = fontSize; labelText.color = Color.white;
        labelText.alignment = TextAnchor.MiddleCenter; labelText.raycastTarget = false;
        return b;
    }
}
