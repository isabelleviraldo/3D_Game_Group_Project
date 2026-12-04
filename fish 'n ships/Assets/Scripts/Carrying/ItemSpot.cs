using UnityEngine;

/*
 * FISH AND SHIPS - ITEM SPOT (Brandon)
 *
 * A place that can hold ONE item, like a counter, plate, or cooking station.
 * Put this on a counter object. When the player is close and presses F while
 * holding something, the item is placed here. Pressing F again picks it back up.
 *
 * Cooking stations can check what's sitting here with:
 *   spot.HasItem
 *   spot.CurrentItem.itemName   (e.g. "fish")
 *   spot.TakeItem()             (removes and returns the item)
 */
public class ItemSpot : MonoBehaviour
{
    [Tooltip("How high above this object's center the item sits")]
    public float placeHeight = 0.6f;

    public PickupItem CurrentItem { get; private set; }
    public bool HasItem => CurrentItem != null;

    public bool Place(PickupItem item)
    {
        if (HasItem || item == null) return false;

        CurrentItem = item;
        item.currentSpot = this;
        item.transform.rotation = Quaternion.identity;
        item.OnPutDown();

        // placeHeight represents the counter surface. Different assets have
        // different pivots: the fish pivot is near its bottom, while the
        // tortilla sphere pivot is at its center. Offset each item so the
        // bottom of its collider rests on the same surface.
        Vector3 targetPosition = transform.position + Vector3.up * placeHeight;
        Collider itemCollider = item.GetComponent<Collider>();
        if (itemCollider != null)
        {
            float pivotToBottom = item.transform.position.y - itemCollider.bounds.min.y;
            targetPosition.y += pivotToBottom;
        }

        item.transform.position = targetPosition;
        return true;
    }

    // Removes the item from this spot and returns it (or null if empty)
    public PickupItem TakeItem()
    {
        PickupItem item = CurrentItem;
        if (item != null) item.currentSpot = null;
        CurrentItem = null;
        return item;
    }

    // Used by PickupItem when the player grabs it off this spot
    public void ClearItem()
    {
        CurrentItem = null;
    }
}
