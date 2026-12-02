using UnityEngine;

/*
 * FISH AND SHIPS - BASIC CUSTOMER DELIVERY
 *
 * Put this on a customer object with an ItemSpot. The player carries the
 * completed fried fish to the customer and presses F near the customer to
 * place it on the customer's ItemSpot.
 */
public class CustomerDelivery : MonoBehaviour
{
    public ItemSpot deliverySpot;
    public string requiredItemName = "fried fish";
    public float deliveryDistance = 2.5f;
    public Transform player;
    public bool showDebugText = true;

    private bool orderComplete;
    private string message = "Bring fried fish.";

    private void Awake()
    {
        if (deliverySpot == null)
        {
            deliverySpot = GetComponent<ItemSpot>();
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null) player = playerObject.transform;
        }
    }

    private void Update()
    {
        if (orderComplete || deliverySpot == null || !deliverySpot.HasItem)
        {
            return;
        }

        PickupItem item = deliverySpot.CurrentItem;
        if (item != null && string.Equals(item.itemName, requiredItemName, System.StringComparison.OrdinalIgnoreCase))
        {
            orderComplete = true;
            message = "Order complete!";
            Debug.Log("Customer received " + requiredItemName + ".", this);
        }
        else if (item != null)
        {
            message = "That is not the requested dish.";
        }
    }

    private void OnGUI()
    {
        if (!showDebugText || player == null || orderComplete)
        {
            return;
        }

        if (Vector3.Distance(player.position, transform.position) <= deliveryDistance)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.textColor = Color.white;
            GUI.Label(
                new Rect(0f, Screen.height - 75f, Screen.width, 35f),
                "Customer: " + message,
                style);
        }
    }
}
