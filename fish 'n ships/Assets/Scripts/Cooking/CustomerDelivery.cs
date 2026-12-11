using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * Customer order and delivery bridge.
 *
 * A new order is selected when Play starts. The previous order is stored so
 * repeated Play tests do not immediately request the same dish again.
 */
public class CustomerDelivery : MonoBehaviour
{
    public ItemSpot deliverySpot;

    [Header("Order selection")]
    [Tooltip("Completed dish names that this customer may request.")]
    public List<string> possibleOrders = new List<string>
    {
        "fried fish",
        "fried fish and chips",
        "grilled fish",
        "grilled fish with rice",
        "grilled fish with vegetables",
        "fish taco",
        "sushi"
    };

    [HideInInspector]
    public string requiredItemName = "fried fish";

    public float deliveryDistance = 2.5f;
    public Transform player;
    public bool showDebugText = true;

    private bool orderComplete;
    public bool OrderComplete => orderComplete; // (Brandon) read by GameGuideHUD
    private string message = "Bring fried fish.";
    private string orderPreferenceKey;

    private void Awake()
    {
        if (deliverySpot == null)
            deliverySpot = GetComponent<ItemSpot>();

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        orderPreferenceKey = "FishAndShips.CustomerDelivery.LastOrder." +
                             gameObject.scene.name + "." + gameObject.name;
    }

    private void Start()
    {
        GenerateOrder();
    }

    public void GenerateOrder()
    {
        if (possibleOrders == null || possibleOrders.Count == 0)
        {
            requiredItemName = "fried fish";
        }
        else
        {
            string previousOrder = PlayerPrefs.GetString(orderPreferenceKey, string.Empty);
            List<string> validOrders = new List<string>();

            foreach (string order in possibleOrders)
            {
                if (!string.IsNullOrWhiteSpace(order) &&
                    !string.Equals(order, previousOrder, StringComparison.OrdinalIgnoreCase))
                {
                    validOrders.Add(order.Trim());
                }
            }

            // If the list only contains one order, allow it to be selected.
            if (validOrders.Count == 0)
            {
                foreach (string order in possibleOrders)
                {
                    if (!string.IsNullOrWhiteSpace(order))
                        validOrders.Add(order.Trim());
                }
            }

            // (Brandon) Prefer dishes no other customer is waiting on, for variety
            List<string> fresh = new List<string>();
            foreach (string order in validOrders)
            {
                bool taken = false;
                foreach (CustomerDelivery other in FindObjectsByType<CustomerDelivery>(FindObjectsSortMode.None))
                {
                    if (other != this && !other.orderComplete &&
                        string.Equals(other.requiredItemName, order, StringComparison.OrdinalIgnoreCase))
                    { taken = true; break; }
                }
                if (!taken) fresh.Add(order);
            }
            if (fresh.Count > 0) validOrders = fresh;

            requiredItemName = validOrders[UnityEngine.Random.Range(0, validOrders.Count)];
            PlayerPrefs.SetString(orderPreferenceKey, requiredItemName);
            PlayerPrefs.Save();
        }

        orderComplete = false;
        message = "Bring " + requiredItemName + ".";
        Debug.Log("Customer order: " + requiredItemName, this);
    }

    private void Update()
    {
        if (orderComplete || deliverySpot == null || !deliverySpot.HasItem)
            return;

        // (Brandon) Spawned customers only take food once they've arrived
        CustomerMover mover = GetComponent<CustomerMover>();
        if (mover != null && !mover.IsWaiting)
            return;

        PickupItem item = deliverySpot.CurrentItem;
        if (item != null && string.Equals(item.itemName, requiredItemName, StringComparison.OrdinalIgnoreCase))
        {
            orderComplete = true;
            message = "Order complete!";
            Debug.Log("Customer received " + requiredItemName + ".", this);

            // (Brandon) Give points (+ speed tip). Spawned customers swim away;
            // a single placed customer just orders again.
            if (mover != null)
            {
                RoundManager.OrderDelivered(requiredItemName, mover.TipForServingNow());
                mover.Leave();
            }
            else
            {
                RoundManager.OrderDelivered(requiredItemName);
                StartCoroutine(NextOrderAfterDelay());
            }
        }
        else if (item != null)
        {
            message = "That is not the requested dish. Bring " + requiredItemName + ".";
        }
    }

    // (Brandon) After a short pause, remove the delivered dish and place a new order.
    // Isabelle's customer spawning can replace this later.
    [Tooltip("Seconds before the customer places a new order")]
    public float secondsUntilNextOrder = 2f;

    private IEnumerator NextOrderAfterDelay()
    {
        yield return new WaitForSeconds(secondsUntilNextOrder);

        if (deliverySpot != null && deliverySpot.HasItem)
        {
            PickupItem dish = deliverySpot.TakeItem();
            if (dish != null) Destroy(dish.gameObject);
        }
        GenerateOrder();
    }

    private void OnGUI()
    {
        if (!showDebugText || player == null || orderComplete)
            return;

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
