using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/*
 * FISH AND SHIPS - GAME GUIDE HUD (Brandon)
 *
 * Clear, readable on-screen guidance (replaces the small overlapping debug
 * text). Put this on an empty GameObject in the gameplay scene.
 *
 *   TOP:    what the customer ordered + the steps to make it
 *   BOTTOM: what you're holding + what to do at the station you're next to
 *
 * It turns off the old debug labels on PlayerCarry, CookingStation,
 * AssemblyStation and CustomerDelivery so text doesn't overlap.
 * (The cooking mini-game visuals - cut outline, thermometer, etc. - stay on.)
 */
public class GameGuideHUD : MonoBehaviour
{
    [Tooltip("Hide the old small debug text on the player/stations/customer")]
    public bool hideOldDebugText = true;

    [Tooltip("How close you need to be for station/item hints")]
    public float hintDistance = 2.5f;

    [Tooltip("Optional: drag a font here. Leave empty for the default.")]
    public Font font;

    private Text orderTitle;
    private Text orderSteps;
    private Text holdingText;
    private Text hintText;

    private PlayerCarry playerCarry;
    private Transform player;

    // Step-by-step instructions for each dish a customer can order
    static readonly Dictionary<string, string> Recipes = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
    {
        { "fried fish",
          "1. Grab a fish   2. Cutting board: press E, trace the shape with the mouse\n" +
          "3. Fryer: press E, pick it up (F) when the thermometer is ORANGE   4. Give it to the customer" },
        { "fried fish and chips",
          "Fried fish: fish -> cutting board -> fryer\n" +
          "Chips: potato -> cutting board -> fryer.  Put both on the assembly counter, then serve" },
        { "grilled fish",
          "1. Cut a fish on the cutting board   2. Pan: press E\n" +
          "3. When SHAKE NOW shows: press E at the pan, then shake the mouse back and forth (x3)   4. Serve" },
        { "grilled fish with rice",
          "Grilled fish: cut fish -> pan.   Cooked rice: rice -> fryer\n" +
          "Put both on the assembly counter, then serve" },
        { "grilled fish with vegetables",
          "Grilled fish: cut fish -> pan.   Cooked vegetable: vegetable -> cutting board -> fryer or pan\n" +
          "Put both on the assembly counter, then serve" },
        { "fish taco",
          "Tortilla + fried or grilled fish + cooked rice (rice -> fryer)\n" +
          "Put all 3 on the assembly counter, press E and scroll the mouse wheel UP steadily" },
        { "sushi",
          "Seaweed + cut fish + cooked rice + cooked vegetable\n" +
          "Put all 4 on the assembly counter, press E and scroll the mouse wheel UP steadily" },
    };

    void Start()
    {
        if (font == null) font = MenuUI.DefaultFont;

        GameObject p = GameObject.Find("Player");
        if (p != null)
        {
            player = p.transform;
            playerCarry = p.GetComponent<PlayerCarry>();
        }

        if (hideOldDebugText) HideOldText();

        Canvas canvas = MenuUI.CreateCanvas("Guide HUD Canvas", 40);

        // --- Top: order ---
        RectTransform top = CreateBox(canvas.transform, new Vector2(0f, 455f), new Vector2(1000f, 150f));
        orderTitle = MenuUI.CreateText(top, "", 40, font, new Vector2(0f, 42f), new Vector2(960f, 56f), MenuUI.TitleColor);
        orderSteps = MenuUI.CreateText(top, "", 24, font, new Vector2(0f, -25f), new Vector2(960f, 80f), Color.white);

        // --- Bottom: holding + hint ---
        RectTransform bottom = CreateBox(canvas.transform, new Vector2(0f, -470f), new Vector2(1100f, 110f));
        holdingText = MenuUI.CreateText(bottom, "", 32, font, new Vector2(0f, 22f), new Vector2(1060f, 46f), Color.white);
        hintText = MenuUI.CreateText(bottom, "", 26, font, new Vector2(0f, -24f), new Vector2(1060f, 46f), new Color(1f, 0.9f, 0.6f));
    }

    void HideOldText()
    {
        foreach (PlayerCarry c in FindObjectsByType<PlayerCarry>(FindObjectsSortMode.None)) c.showDebugText = false;
        foreach (CookingStation s in FindObjectsByType<CookingStation>(FindObjectsSortMode.None)) s.showDebugText = false;
        foreach (AssemblyStation s in FindObjectsByType<AssemblyStation>(FindObjectsSortMode.None)) s.showDebugText = false;
        foreach (CustomerDelivery c in FindObjectsByType<CustomerDelivery>(FindObjectsSortMode.None)) c.showDebugText = false;
    }

    RectTransform CreateBox(Transform parent, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject("Box", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        return rt;
    }

    void Update()
    {
        if (orderTitle == null) return;
        UpdateOrder();
        UpdateBottom();
    }

    void UpdateOrder()
    {
        CustomerDelivery customer = FindFirstObjectByType<CustomerDelivery>();
        if (customer == null)
        {
            orderTitle.text = "No customer yet";
            orderSteps.text = "";
            return;
        }

        string dish = customer.requiredItemName;
        orderTitle.text = "ORDER:  " + Capitalize(dish);
        orderSteps.text = Recipes.TryGetValue(dish ?? "", out string steps) ? steps : "";
    }

    void UpdateBottom()
    {
        holdingText.text = playerCarry != null && playerCarry.IsHoldingItem
            ? "Holding: " + Capitalize(playerCarry.HeldItemName)
            : "Hands empty";

        hintText.text = player != null ? NearbyHint() : "";
    }

    string NearbyHint()
    {
        // Cooking stations
        CookingStation station = Nearest(FindObjectsByType<CookingStation>(FindObjectsSortMode.None));
        if (station != null)
            return StationName(station) + ":  " + station.LastMessage;

        // Assembly counter
        AssemblyStation assembly = Nearest(FindObjectsByType<AssemblyStation>(FindObjectsSortMode.None));
        if (assembly != null)
            return "Assembly counter:  " + assembly.LastMessage;

        // Customer
        CustomerDelivery customer = Nearest(FindObjectsByType<CustomerDelivery>(FindObjectsSortMode.None));
        if (customer != null)
            return "Customer wants " + customer.requiredItemName + "  -  press F to hand it over";

        // Something to pick up
        if (playerCarry != null && !playerCarry.IsHoldingItem)
        {
            PickupItem item = Nearest(FindObjectsByType<PickupItem>(FindObjectsSortMode.None), 2f);
            if (item != null) return "Press F to pick up " + item.itemName;
        }

        return playerCarry != null && playerCarry.IsHoldingItem
            ? "Press F to put it down"
            : "WASD to move   Space to dash   Esc to pause";
    }

    T Nearest<T>(T[] things, float maxDistance = -1f) where T : Component
    {
        if (maxDistance < 0f) maxDistance = hintDistance;
        T best = null;
        float bestDist = maxDistance;
        foreach (T t in things)
        {
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            Vector3 a = t.transform.position; a.y = 0f;
            Vector3 b = player.position; b.y = 0f;
            float d = Vector3.Distance(a, b);
            if (d <= bestDist) { best = t; bestDist = d; }
        }
        return best;
    }

    static string StationName(CookingStation s)
    {
        switch (s.stationType)
        {
            case CookingStation.StationType.CuttingBoard: return "Cutting board";
            case CookingStation.StationType.Fryer: return "Fryer";
            case CookingStation.StationType.Pan: return "Pan";
            default: return s.name;
        }
    }

    static string Capitalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return char.ToUpper(s[0]) + s.Substring(1);
    }
}
