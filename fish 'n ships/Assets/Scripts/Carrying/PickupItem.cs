using UnityEngine;
using System.Collections.Generic;

/*
 * FISH AND SHIPS - PICKUP ITEM (Brandon)
 *
 * Put this on anything the player can pick up (fish, rice, vegetables...).
 * The object also needs a Collider so it can be found and sit on the floor.
 *
 * itemName should match the names the cooking/order scripts use:
 *   "fish", "rice", "vegetable", "tortilla", "seaweed", "potato"
 */
public class PickupItem : MonoBehaviour
{
    [Tooltip("Ingredient name used by the cooking scripts, e.g. fish, rice, vegetable")]
    public string itemName = "fish";

    // Which counter/spot this item is sitting on (null if it's on the floor or being held)
    [HideInInspector] public ItemSpot currentSpot;

    // Assembly progress travels with the carried item.
    [HideInInspector] public string assemblyType;
    [HideInInspector] public List<string> assemblyIngredients = new List<string>();

    private Collider itemCollider;
    private Rigidbody itemRigidbody;

    void Awake()
    {
        itemCollider = GetComponent<Collider>();
        itemRigidbody = GetComponent<Rigidbody>();
    }

    // Called by PlayerCarry when the player picks this up
    public void OnPickedUp()
    {
        if (currentSpot != null)
        {
            currentSpot.ClearItem(this);
            currentSpot = null;
        }

        // Turn off collision while held so it doesn't bump into the player
        if (itemCollider != null) itemCollider.enabled = false;
        if (itemRigidbody != null) itemRigidbody.isKinematic = true;
    }

    // Called by PlayerCarry when the player puts this down
    public void OnPutDown()
    {
        if (itemCollider != null) itemCollider.enabled = true;
        // Items stay still where they're placed (no physics tumbling)
        if (itemRigidbody != null) itemRigidbody.isKinematic = true;
    }
}
