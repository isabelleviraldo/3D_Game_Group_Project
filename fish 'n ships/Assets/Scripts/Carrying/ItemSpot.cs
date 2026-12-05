using UnityEngine;

/*
 * FISH AND SHIPS - ITEM SPOT (Brandon, with fixes from Isabelle)
 *
 * A place that holds items: a counter, plate, or cooking station.
 * The player presses F near it to put down / pick up.
 *
 *  - Items are placed ON TOP of this object's collider automatically
 *    (measured every time, so nothing sinks into the counter).
 *  - Cooking stations (CookingStation / AssemblyStation) hold 1 item.
 *    Plain counters fit as many items as their length allows, side by side.
 *    You can force a number with Max Items.
 *
 * Cooking stations can check what's sitting here with:
 *   spot.HasItem
 *   spot.CurrentItem.itemName   (e.g. "fish")
 *   spot.TakeItem()             (removes and returns the item)
 */
public class ItemSpot : MonoBehaviour
{
    [Tooltip("0 = automatic (stations hold 1, plain counters fit as many as their length allows)")]
    public int maxItems = 0;

    [Tooltip("Room each item needs on a counter (used for the automatic count)")]
    public float itemSpacing = 0.8f;

    [Tooltip("Put items on top of this object's collider. If off (or there is no collider), Place Height is used.")]
    public bool snapToColliderTop = true;

    [Tooltip("Only used when there's no collider to measure: height of the surface above this object's position")]
    public float placeHeight = 0.6f;

    private PickupItem[] slots;

    // ---------- What's here ----------

    public PickupItem CurrentItem
    {
        get
        {
            Clean();
            foreach (PickupItem item in slots) if (item != null) return item;
            return null;
        }
    }

    public bool HasItem => CurrentItem != null;

    public bool IsFull
    {
        get
        {
            Clean();
            foreach (PickupItem item in slots) if (item == null) return false;
            return true;
        }
    }

    public int Capacity
    {
        get
        {
            if (maxItems > 0) return maxItems;

            // Stations and customers work with one item at a time
            if (GetComponentInParent<CookingStation>() != null) return 1;
            if (GetComponentInParent<AssemblyStation>() != null) return 1;
            if (GetComponentInParent<CustomerDelivery>() != null) return 1;

            Collider c = SurfaceCollider();
            if (c == null) return 1;
            float length = Mathf.Max(c.bounds.size.x, c.bounds.size.z);
            return Mathf.Clamp(Mathf.FloorToInt(length / Mathf.Max(0.1f, itemSpacing)), 1, 4);
        }
    }

    // Middle of the counter top (used for "which counter am I facing")
    public Vector3 SurfaceCenter
    {
        get
        {
            Collider c = SurfaceCollider();
            Vector3 center = c != null ? c.bounds.center : transform.position;
            center.y = SurfaceY();
            return center;
        }
    }

    // ---------- Placing / removing ----------

    public bool Place(PickupItem item)
    {
        if (item == null) return false;
        Clean();

        int free = -1;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == item) return false;
            if (slots[i] == null && free < 0) free = i;
        }
        if (free < 0) return false;

        slots[free] = item;
        item.currentSpot = this;
        item.transform.rotation = Quaternion.identity;
        item.OnPutDown();
        PositionItem(free);
        return true;
    }

    // Removes the first item from this spot and returns it (or null if empty)
    public PickupItem TakeItem()
    {
        Clean();
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            PickupItem item = slots[i];
            slots[i] = null;
            item.currentSpot = null;
            return item;
        }
        return null;
    }

    // Used by PickupItem when the player grabs a specific item off this spot
    public void ClearItem(PickupItem item)
    {
        Clean();
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] == item) slots[i] = null;
    }

    // Old version (clears the first item) kept so older code still works
    public void ClearItem()
    {
        TakeItem();
    }

    // Re-seat every item on the surface (e.g. after a dish changed shape)
    public void RefreshPositions()
    {
        Clean();
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] != null) PositionItem(i);
    }

    // ---------- Helpers ----------

    void Clean()
    {
        int capacity = Capacity;
        if (slots == null || slots.Length != capacity)
        {
            PickupItem[] old = slots;
            slots = new PickupItem[capacity];
            if (old != null)
                for (int i = 0; i < old.Length && i < capacity; i++) slots[i] = old[i];
        }

        // Forget items that were destroyed or moved somewhere else
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) { slots[i] = null; continue; }
            if (slots[i].currentSpot != this) slots[i] = null;
        }
    }

    Collider SurfaceCollider()
    {
        foreach (Collider c in GetComponents<Collider>())
            if (c != null && c.enabled && !c.isTrigger) return c;
        return null;
    }

    float SurfaceY()
    {
        // Customers: keep the old height setting (their collider top is their head)
        if (snapToColliderTop && GetComponentInParent<CustomerDelivery>() == null)
        {
            Collider c = SurfaceCollider();
            if (c != null)
            {
                Physics.SyncTransforms();
                return c.bounds.max.y;
            }
        }
        return transform.position.y + placeHeight;
    }

    Vector3 SlotPosition(int index)
    {
        Collider c = SurfaceCollider();
        Vector3 center = c != null ? c.bounds.center : transform.position;
        int count = slots.Length;
        if (c == null || count <= 1) return center;

        // Spread items along the counter's long side
        Vector3 size = c.bounds.size;
        bool alongX = size.x >= size.z;
        float length = alongX ? size.x : size.z;
        float step = length / count;
        float offset = (index - (count - 1) / 2f) * step;
        return center + (alongX ? Vector3.right : Vector3.forward) * offset;
    }

    void PositionItem(int index)
    {
        PickupItem item = slots[index];
        if (item == null) return;

        float surfaceY = SurfaceY();
        Vector3 target = SlotPosition(index);
        target.y = surfaceY;
        item.transform.position = target;

        // Rest the BOTTOM of the item's collider on the surface. Always measure
        // fresh so we never use a stale size from when it was being carried.
        Collider itemCollider = item.GetComponent<Collider>();
        if (itemCollider != null)
        {
            bool wasEnabled = itemCollider.enabled;
            itemCollider.enabled = true;
            Physics.SyncTransforms();
            item.transform.position += Vector3.up * (surfaceY - itemCollider.bounds.min.y + 0.005f);
            itemCollider.enabled = wasEnabled;
        }
    }
}
