using UnityEngine;
using UnityEngine.InputSystem;

/*
 * FISH AND SHIPS - PLAYER CARRY (Brandon)
 *
 * Overcooked-style carrying: the player holds ONE item at a time.
 * Put this on the Player (next to PlayerMovement).
 *
 * Controls:
 *   F = pick up the closest item, or put down what you're holding
 *       (on a nearby empty ItemSpot/counter if there is one, otherwise on the floor)
 *
 * For other scripts (cooking, fishing):
 *   playerCarry.IsHoldingItem   -> true/false
 *   playerCarry.HeldItemName    -> e.g. "fish" (or null)
 *   playerCarry.TakeHeldItem()  -> removes the held item and returns it
 *   playerCarry.GiveItem(item)  -> puts an item in the player's hands (returns false if hands are full)
 */
public class PlayerCarry : MonoBehaviour
{
    [Tooltip("How close the player must be to pick up an item or use a counter")]
    public float reachDistance = 2f;

    [Tooltip("Where the held item floats, relative to the player (x = right, y = up, z = forward)")]
    public Vector3 holdOffset = new Vector3(0f, 0.6f, 0.8f);

    [Tooltip("Show on-screen text for testing")]
    public bool showDebugText = true;

    public PickupItem HeldItem { get; private set; }
    public bool IsHoldingItem => HeldItem != null;
    public string HeldItemName => HeldItem != null ? HeldItem.itemName : null;

    void Update()
    {
        if (PauseMenu.IsPaused || RoundManager.IsGameOver || FishingAssist.PlayerBusyFishing) return; // ignore input while paused / after time's up / fishing

        var kb = Keyboard.current;
        if (kb != null && kb.fKey.wasPressedThisFrame)
        {
            if (IsHoldingItem) PutDown();
            else TryPickUp();
        }

        // Keep the held item in front of the player
        if (HeldItem != null)
        {
            HeldItem.transform.position = transform.TransformPoint(holdOffset);
            HeldItem.transform.rotation = transform.rotation;
        }
    }

    // ---------- Picking up ----------

    void TryPickUp()
    {
        PickupItem nearest = FindNearestItem();
        if (nearest != null) GiveItem(nearest);
    }

    public bool GiveItem(PickupItem item)
    {
        if (IsHoldingItem || item == null) return false;

        // Let an active cooking station decide what happens when the player
        // picks an item up. Fryers use this to resolve fish/fried fish/burned
        // fish based on the current heat color. Active cooking stations can
        // also prevent the item from being removed at the wrong time.
        if (item.currentSpot != null)
        {
            CookingStation station = item.currentSpot.GetComponentInParent<CookingStation>();
            if (station != null && !station.TryPrepareItemForPickup(item))
            {
                return false;
            }

            AssemblyStation assemblyStation = item.currentSpot.GetComponentInParent<AssemblyStation>();
            if (assemblyStation != null && !assemblyStation.CanPickUpItem())
            {
                return false;
            }
        }

        HeldItem = item;
        item.OnPickedUp();
        Debug.Log("Picked up " + item.itemName);
        return true;
    }

    // ---------- Putting down ----------

    void PutDown()
    {
        PickupItem item = HeldItem;

        // An occupied assembly bench may combine the held ingredient with
        // the ingredient already on the bench.
        AssemblyStation assemblyStation = FindNearestAssemblyStation();
        if (assemblyStation != null && assemblyStation.TryPlaceOrCombine(item))
        {
            HeldItem = null;
            return;
        }

        // 1. Prefer an empty counter/spot within reach
        ItemSpot spot = FindNearestEmptySpot();
        if (spot != null)
        {
            HeldItem = null;
            spot.Place(item);
            Debug.Log("Placed " + item.itemName + " on " + spot.name);
            return;
        }

        // 2. Otherwise drop it on the floor in front of the player
        Vector3 dropPoint = transform.position + transform.forward * 1f;
        float floorY = transform.position.y - 1f;
        if (Physics.Raycast(dropPoint + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 10f))
        {
            // In front of us is a counter/station/crate/item, not floor -> it's full,
            // so keep holding the item instead of piling it on top (Overcooked style)
            Collider hitCollider = hit.collider;
            if (hitCollider.GetComponentInParent<ItemSpot>() != null ||
                hitCollider.GetComponentInParent<IngredientCrate>() != null ||
                hitCollider.GetComponentInParent<PickupItem>() != null ||
                hitCollider.GetComponentInParent<CookingStation>() != null ||
                hitCollider.GetComponentInParent<AssemblyStation>() != null)
            {
                ShowMessage("No room here");
                return;
            }
            floorY = hit.point.y;
        }
        HeldItem = null;
        dropPoint.y = floorY;
        item.transform.position = dropPoint;
        item.transform.rotation = Quaternion.identity;
        item.OnPutDown();

        // Rest the BOTTOM of the item's collider on the floor (not its middle),
        // so tall or centered items don't sink into the ground
        Collider itemCollider = item.GetComponent<Collider>();
        if (itemCollider != null)
        {
            Physics.SyncTransforms();
            item.transform.position += Vector3.up * (floorY - itemCollider.bounds.min.y + 0.01f);
        }
        Debug.Log("Dropped " + item.itemName);
    }

    // Knocked out of your hands (e.g. hit by a barrel): lands on the floor nearby
    public void DropHeldItem()
    {
        PickupItem item = HeldItem;
        if (item == null) return;
        HeldItem = null;

        Vector2 r = Random.insideUnitCircle.normalized * 1.2f;
        Vector3 pos = transform.position + new Vector3(r.x, 0f, r.y);
        CharacterController cc = GetComponent<CharacterController>();
        float floorY = cc != null ? cc.bounds.min.y : transform.position.y - 1f;
        pos.y = floorY;

        item.transform.position = pos;
        item.transform.rotation = Quaternion.identity;
        item.OnPutDown();

        Collider itemCollider = item.GetComponent<Collider>();
        if (itemCollider != null)
        {
            Physics.SyncTransforms();
            item.transform.position += Vector3.up * (floorY - itemCollider.bounds.min.y + 0.01f);
        }
        ShowMessage("Dropped it!");
    }

    // Lets other scripts (like a cooking station) take the item from the player
    public PickupItem TakeHeldItem()
    {
        PickupItem item = HeldItem;
        HeldItem = null;
        return item;
    }

    // ---------- Finding things nearby ----------

    PickupItem FindNearestItem()
    {
        PickupItem best = null;
        float bestDist = reachDistance;
        foreach (PickupItem item in FindObjectsByType<PickupItem>(FindObjectsSortMode.None))
        {
            if (item == HeldItem) continue;
            float d = FlatDistance(item.transform.position);
            if (d <= bestDist) { best = item; bestDist = d; }
        }
        return best;
    }

    ItemSpot FindNearestEmptySpot()
    {
        // Prefer the counter in front of the player, not just the closest one
        Vector3 facePoint = transform.position + transform.forward * 1f;
        ItemSpot best = null;
        float bestScore = float.MaxValue;
        foreach (ItemSpot spot in FindObjectsByType<ItemSpot>(FindObjectsSortMode.None))
        {
            if (spot.IsFull) continue;
            Vector3 center = spot.SurfaceCenter;
            if (FlatDistance(center) > reachDistance + 0.5f) continue;

            Vector3 a = facePoint; a.y = 0f;
            Vector3 b = center; b.y = 0f;
            float score = Vector3.Distance(a, b);
            if (score < bestScore) { best = spot; bestScore = score; }
        }
        return best;
    }

    AssemblyStation FindNearestAssemblyStation()
    {
        AssemblyStation best = null;
        float bestDist = reachDistance;

        foreach (AssemblyStation station in FindObjectsByType<AssemblyStation>(FindObjectsSortMode.None))
        {
            if (station == null || station.itemSpot == null)
                continue;

            float d = FlatDistance(station.transform.position);
            if (d <= bestDist)
            {
                best = station;
                bestDist = d;
            }
        }

        return best;
    }

    // Distance along the floor only (ignores height difference)
    float FlatDistance(Vector3 point)
    {
        Vector3 a = transform.position; a.y = 0f;
        point.y = 0f;
        return Vector3.Distance(a, point);
    }

    // ---------- Short on-screen messages ----------

    private string flashMessage;
    private float flashUntil;

    void ShowMessage(string message)
    {
        flashMessage = message;
        flashUntil = Time.unscaledTime + 1.5f;
    }

    // ---------- Test text ----------

    void OnGUI()
    {
        if (!showDebugText) return;

        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        style.normal.textColor = Color.white;

        string text;
        if (flashMessage != null && Time.unscaledTime < flashUntil)
            text = flashMessage;
        else if (IsHoldingItem)
            text = "Holding: " + HeldItemName + "   (F to put down)";
        else if (FindNearestItem() != null)
            text = "Press F to pick up " + FindNearestItem().itemName;
        else
            text = "Hands empty";

        GUI.Label(new Rect(20, Screen.height - 50, 600, 40), text, style);
    }
}
