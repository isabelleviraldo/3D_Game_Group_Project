using UnityEngine;
using UnityEngine.InputSystem;

/*
 * FISH AND SHIPS - BASIC COOKING STATION BRIDGE
 *
 * This connects Brandon's one-item-at-a-time carrying system to the cooking
 * minigames without adding an inventory.
 *
 * Prototype flow:
 *   CuttingBoard: fish -> cut fish
 *   Fryer:        cut fish -> fried fish
 *
 * Player controls:
 *   F: place or pick up an item using PlayerCarry/ItemSpot.
 *   E: interact with a nearby station and start its cooking action.
 *
 * The item stays in the station's ItemSpot while the minigame runs. After a
 * successful action, the PickupItem name changes and the player can pick it up
 * again with F.
 */
public class CookingStation : MonoBehaviour
{
    public enum StationType
    {
        CuttingBoard,
        Fryer
    }

    [Header("Station setup")]
    public StationType stationType;
    public ItemSpot itemSpot;
    public CookingActionController cookingActions;
    public Transform player;
    [Min(0.1f)] public float interactDistance = 2.5f;

    [Header("Ingredient names")]
    public string cuttingInputName = "fish";
    public string cuttingOutputName = "cut fish";
    public string fryerInputName = "cut fish";
    public string fryerOutputName = "fried fish";

    [Header("Debug display")]
    public bool showDebugText = true;

    private bool actionRunning;
    private string lastMessage = "Place an item here, then press E.";

    private void Awake()
    {
        if (itemSpot == null)
        {
            itemSpot = GetComponent<ItemSpot>();
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null) player = playerObject.transform;
        }

        if (cookingActions == null)
        {
            cookingActions = FindFirstObjectByType<CookingActionController>();
        }
    }

    private void Update()
    {
        if (player == null || itemSpot == null || cookingActions == null)
        {
            return;
        }

        if (actionRunning)
        {
            CheckActionResult();
        }

        if (Vector3.Distance(player.position, transform.position) > interactDistance)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            TryStartAction();
        }
    }

    private void TryStartAction()
    {
        if (actionRunning)
        {
            lastMessage = "This station is already active.";
            return;
        }

        if (!itemSpot.HasItem || itemSpot.CurrentItem == null)
        {
            lastMessage = "Place the correct item here first.";
            return;
        }

        string itemName = itemSpot.CurrentItem.itemName;
        if (stationType == StationType.CuttingBoard)
        {
            if (!NamesMatch(itemName, cuttingInputName))
            {
                lastMessage = "The cutting board needs a raw fish.";
                return;
            }

            cookingActions.StartCutting(itemName);
            actionRunning = true;
            lastMessage = "Cutting started.";
        }
        else
        {
            if (!NamesMatch(itemName, fryerInputName))
            {
                lastMessage = "The fryer needs cut fish.";
                return;
            }

            cookingActions.StartFrying(itemName);
            actionRunning = true;
            lastMessage = "Frying started. Remove it during orange.";
        }
    }

    private void CheckActionResult()
    {
        if (!cookingActions.ActionSucceeded && !cookingActions.ActionBurned)
        {
            return;
        }

        if (itemSpot == null || !itemSpot.HasItem || itemSpot.CurrentItem == null)
        {
            actionRunning = false;
            cookingActions.ResetAction();
            return;
        }

        PickupItem item = itemSpot.CurrentItem;
        if (cookingActions.ActionSucceeded)
        {
            item.itemName = stationType == StationType.CuttingBoard
                ? cuttingOutputName
                : fryerOutputName;
            lastMessage = "Complete. Press F to pick it up.";
        }
        else
        {
            item.itemName = "burned fish";
            lastMessage = "Burned. Press F to remove it.";
        }

        actionRunning = false;
        cookingActions.ResetAction();
    }

    private bool NamesMatch(string first, string second)
    {
        return string.Equals(first, second, System.StringComparison.OrdinalIgnoreCase);
    }

    private void OnGUI()
    {
        if (!showDebugText || player == null)
        {
            return;
        }

        if (Vector3.Distance(player.position, transform.position) <= interactDistance)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.textColor = Color.white;

            GUI.Label(
                new Rect(0f, Screen.height - 115f, Screen.width, 35f),
                $"{name}: Press E to interact\n{lastMessage}",
                style);
        }
    }
}
