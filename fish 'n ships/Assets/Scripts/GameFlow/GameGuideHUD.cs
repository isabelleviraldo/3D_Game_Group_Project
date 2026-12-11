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

    // Order bubbles floating over each customer's head
    [Tooltip("Show each customer's order above their head")]
    public bool showOrderBubbles = true;
    public float bubbleHeight = 1.25f;
    private RectTransform canvasRect;
    private Transform bubbleParent;
    private readonly Dictionary<CustomerDelivery, Text> bubbles = new Dictionary<CustomerDelivery, Text>();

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
          "3. When SHAKE NOW shows: press E at the pan, then wiggle the mouse back and forth (x2)   4. Serve" },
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

    [Tooltip("Shorter, simpler pan shaking (2 shakes, every 6 seconds)")]
    public bool easierPan = true;
    CookingActionController cooking;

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

        // (Brandon) Make pan shaking quicker/easier so it fits in a 3 minute round
        cooking = FindFirstObjectByType<CookingActionController>();
        if (cooking != null && easierPan)
        {
            cooking.secondsBetweenShakeRequests = 6f;  // was 30
            cooking.shakeWindowSeconds = 12f;          // was 20
            cooking.shakeSignalDelaySeconds = 0f;      // was 2
            cooking.shakesRequired = 2;                // was 3
            cooking.whiteHeatSeconds = 10f;            // fryer: not ready (was 20)
            cooking.yellowHeatSeconds = 10f;           // fryer: almost (was 20)
            cooking.orangeHeatSeconds = 15f;           // fryer: READY window (was 20)
        }

        Canvas canvas = MenuUI.CreateCanvas("Guide HUD Canvas", 40);

        // --- Top: order ---
        RectTransform top = CreateBox(canvas.transform, new Vector2(0f, 420f), new Vector2(1100f, 230f));
        orderTitle = MenuUI.CreateText(top, "", 32, font, new Vector2(0f, 65f), new Vector2(1060f, 90f), MenuUI.TitleColor);
        orderSteps = MenuUI.CreateText(top, "", 23, font, new Vector2(0f, -50f), new Vector2(1060f, 120f), Color.white);
        canvasRect = canvas.GetComponent<RectTransform>();
        bubbleParent = canvas.transform;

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
        UpdateBubbles();
    }

    void UpdateBubbles()
    {
        Camera cam = Camera.main;
        List<CustomerDelivery> gone = new List<CustomerDelivery>();
        foreach (var pair in bubbles)
            if (pair.Key == null) gone.Add(pair.Key);
        foreach (CustomerDelivery c in gone) { if (bubbles[c] != null) Destroy(bubbles[c].transform.parent.gameObject); bubbles.Remove(c); }

        foreach (CustomerDelivery c in FindObjectsByType<CustomerDelivery>(FindObjectsSortMode.None))
        {
            CustomerMover m = c.GetComponent<CustomerMover>();
            bool show = showOrderBubbles && cam != null && c.gameObject.activeInHierarchy
                        && !c.OrderComplete && (m == null || m.IsWaiting);

            if (!bubbles.TryGetValue(c, out Text label))
            {
                RectTransform box = CreateBox(bubbleParent, Vector2.zero, new Vector2(150f, 56f));
                box.name = "Order Bubble";
                box.SetAsFirstSibling(); // draw behind the order / hint boxes
                label = MenuUI.CreateText(box, "", 19, font, Vector2.zero, new Vector2(146f, 54f), Color.white);
                bubbles[c] = label;
            }
            GameObject bubble = label.transform.parent.gameObject;

            Vector3 screen = show ? cam.WorldToScreenPoint(c.transform.position + Vector3.up * bubbleHeight) : Vector3.zero;
            if (!show || screen.z < 0f) { bubble.SetActive(false); continue; }
            bubble.SetActive(true);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            ((RectTransform)bubble.transform).anchoredPosition = local;

            float patience = PatienceOf(c);
            if (patience < float.MaxValue)
            {
                label.text = ShortName(c.requiredItemName) + "\n" + FormatTime(patience);
                float frac = m != null ? m.PatienceFraction : 1f;
                label.color = frac > 0.5f ? Color.white : (frac > 0.25f ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.4f, 0.35f));
            }
            else
            {
                label.text = ShortName(c.requiredItemName);
                label.color = Color.white;
            }
        }
    }

    void UpdateOrder()
    {
        // All customers currently waiting, most impatient first
        List<CustomerDelivery> waiting = new List<CustomerDelivery>();
        int onTheWay = 0;
        foreach (CustomerDelivery c in FindObjectsByType<CustomerDelivery>(FindObjectsSortMode.None))
        {
            if (c.OrderComplete) continue;
            CustomerMover m = c.GetComponent<CustomerMover>();
            if (m != null && !m.IsWaiting)
            {
                if (m.CurrentState == CustomerMover.State.Arriving) onTheWay++;
                continue;
            }
            waiting.Add(c);
        }
        waiting.Sort((a, b) => PatienceOf(a).CompareTo(PatienceOf(b)));

        if (waiting.Count == 0)
        {
            orderTitle.text = onTheWay > 0 ? "A customer is on the way..." : "No orders right now";
            orderSteps.text = "";
            return;
        }

        // e.g. "ORDERS:  Fish Taco (1:05)   |   Sushi (1:52)"
        List<string> parts = new List<string>();
        foreach (CustomerDelivery c in waiting)
        {
            float p = PatienceOf(c);
            parts.Add(Capitalize(c.requiredItemName) + (p < float.MaxValue ? " (" + FormatTime(p) + ")" : ""));
        }
        orderTitle.text = "ORDERS:  " + string.Join("   |   ", parts);

        string first = waiting[0].requiredItemName ?? "";
        orderSteps.text = Recipes.TryGetValue(first, out string steps)
            ? Capitalize(first) + ":  " + steps
            : "";
    }

    static float PatienceOf(CustomerDelivery c)
    {
        CustomerMover m = c.GetComponent<CustomerMover>();
        return m != null ? m.PatienceLeft : float.MaxValue;
    }

    static string FormatTime(float seconds)
    {
        int s = Mathf.CeilToInt(seconds);
        return (s / 60) + ":" + (s % 60).ToString("00");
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
        // Fishing (Jason's mini-game)
        FishingGame fishing = FindFirstObjectByType<FishingGame>();
        if (fishing != null && fishing.IsFishing)
            return "Fishing!  HOLD SPACE to swing your bar, LET GO on a yellow target";
        FishingRod rod = Nearest(FindObjectsByType<FishingRod>(FindObjectsSortMode.None), 3f);
        if (rod != null)
            return "Fishing spot:  press E to fish";

        // Pan (works from anywhere on the deck so you don't miss it)
        if (cooking != null && cooking.CurrentAction == CookingActionController.CookingAction.PanCooking && !cooking.ActionBurned)
        {
            if (cooking.IsWaitingForShake && cooking.PanSelected)
                return "SHAKE!  Wiggle the mouse quickly left-right";
            if (cooking.IsWaitingForShake)
                return "PAN: SHAKE NOW!  Go to the pan and press E, then wiggle the mouse";
            if (cooking.CompletedShakes >= cooking.shakesRequired && !cooking.ActionSucceeded)
                return "Pan is done!  Press E at the pan to finish it";
        }

        // Fryer status (works from anywhere on the deck)
        if (cooking != null && cooking.CurrentAction == CookingActionController.CookingAction.Frying &&
            !cooking.ActionSucceeded && !cooking.ActionBurned)
        {
            switch (cooking.CurrentHeatColor)
            {
                case CookingActionController.HeatColor.White:  return "Fryer: cooking... (not ready yet)";
                case CookingActionController.HeatColor.Yellow: return "Fryer: almost ready...";
                case CookingActionController.HeatColor.Orange: return "FRYER IS READY!  Go press F to take it out before it burns";
                case CookingActionController.HeatColor.Red:    return "FRYER IS BURNING!  Take it out now";
            }
        }

        // Cooking stations
        CookingStation station = Nearest(FindObjectsByType<CookingStation>(FindObjectsSortMode.None));
        if (station != null)
        {
            ItemSpot spot = station.GetComponent<ItemSpot>();
            string onIt = spot != null && spot.CurrentItem != null ? spot.CurrentItem.itemName : "";
            if (station.LastMessage.StartsWith("This ingredient cannot") &&
                (onIt == "fish" || onIt == "vegetable" || onIt == "potato") &&
                station.stationType != CookingStation.StationType.CuttingBoard)
                return StationName(station) + ":  Cut the " + onIt + " on the cutting board first!";
            return StationName(station) + ":  " + station.LastMessage;
        }

        // Assembly counter
        AssemblyStation assembly = Nearest(FindObjectsByType<AssemblyStation>(FindObjectsSortMode.None));
        if (assembly != null)
            return "Assembly counter:  " + assembly.LastMessage;

        // Customer
        CustomerDelivery customer = Nearest(FindObjectsByType<CustomerDelivery>(FindObjectsSortMode.None));
        if (customer != null && !customer.OrderComplete)
        {
            CustomerMover m = customer.GetComponent<CustomerMover>();
            if (m == null || m.IsWaiting)
                return "Customer wants " + customer.requiredItemName + "  -  press F to hand it over";
        }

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

    // Short dish names so bubbles stay small
    static string ShortName(string dish)
    {
        switch ((dish ?? "").Trim().ToLower())
        {
            case "grilled fish with vegetables": return "Grilled fish + veg";
            case "grilled fish with rice": return "Grilled fish + rice";
            case "fried fish and chips": return "Fish & chips";
            default: return Capitalize(dish);
        }
    }

    static string Capitalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return char.ToUpper(s[0]) + s.Substring(1);
    }
}
