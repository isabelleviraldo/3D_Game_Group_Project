using UnityEngine;

/*
 * FISH AND SHIPS - INGREDIENT CRATE (Brandon)
 *
 * Endless ingredient supply, Overcooked style.
 * Put this on a counter. One ingredient always sits on top of it. When the
 * player picks it up (F), a fresh copy appears right away.
 *
 * Setup:
 *   1. Add this component to a counter.
 *   2. Drag an ingredient from the scene (something with a PickupItem and a
 *      Collider, e.g. the rice) into "Item Template". That object gets hidden
 *      and used as the model for every copy.
 *   3. (Optional) Set Item Name to override the name, e.g. "rice".
 *   4. Adjust Spawn Height if the item floats or sinks into the counter.
 */
public class IngredientCrate : MonoBehaviour
{
    [Tooltip("An ingredient object to copy (needs PickupItem + Collider)")]
    public PickupItem itemTemplate;

    [Tooltip("Leave empty to keep the template's name (e.g. rice, potato, tortilla, vegetable)")]
    public string itemName = "";

    [Tooltip("Height of the counter top above this object's position")]
    public float spawnHeight = 1f;

    private PickupItem currentItem;
    private PickupItem source;

    void Start()
    {
        if (itemTemplate == null)
        {
            Debug.LogWarning(name + ": IngredientCrate has no Item Template set.", this);
            return;
        }

        // Make a hidden copy to clone from, so the original can be anywhere
        source = Instantiate(itemTemplate, transform);
        source.name = itemTemplate.name + " (crate source)";
        source.gameObject.SetActive(false);

        // If the template lives in the scene, hide it so it doesn't float around
        if (itemTemplate.gameObject.scene.IsValid())
            itemTemplate.gameObject.SetActive(false);

        SpawnItem();
    }

    void Update()
    {
        if (source == null) return;

        // The item on top was picked up (or destroyed/used) -> put a fresh one out
        if (currentItem == null || !IsStillOnCrate(currentItem))
        {
            SpawnItem();
        }
    }

    bool IsStillOnCrate(PickupItem item)
    {
        // Picked-up items have their collider turned off by PickupItem.OnPickedUp
        Collider c = item.GetComponent<Collider>();
        if (c != null && !c.enabled) return false;

        Vector3 a = item.transform.position; a.y = 0f;
        Vector3 b = transform.position; b.y = 0f;
        return Vector3.Distance(a, b) < 0.5f;
    }

    void SpawnItem()
    {
        PickupItem item = Instantiate(source);
        item.gameObject.SetActive(true);
        item.name = (string.IsNullOrWhiteSpace(itemName) ? source.itemName : itemName) + " (from crate)";
        if (!string.IsNullOrWhiteSpace(itemName)) item.itemName = itemName.Trim();
        item.currentSpot = null;

        // Rest the bottom of the item on the counter top
        Vector3 target = transform.position + Vector3.up * spawnHeight;
        item.transform.position = target;
        item.transform.rotation = Quaternion.identity;
        Collider col = item.GetComponent<Collider>();
        if (col != null)
        {
            Physics.SyncTransforms();
            target.y += item.transform.position.y - col.bounds.min.y;
            item.transform.position = target;
        }

        item.OnPutDown();
        currentItem = item;
    }
}
