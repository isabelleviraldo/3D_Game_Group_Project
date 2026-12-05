using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * Bridge between ItemSpot/PickupItem and the cooking action controller.
 *
 * Station recipes:
 *   Cutting board: fish, vegetables, potatoes
 *   Fryer:        fish, rice, potatoes, vegetables
 *   Pan:          fish and vegetables
 *
 * E starts an action. Fryer results are resolved when the player picks the
 * item up with F. Pan cooking runs in the background; E selects the pan when
 * a shake prompt is active.
 */
public class CookingStation : MonoBehaviour
{
    public enum StationType
    {
        CuttingBoard,
        Fryer,
        Pan
    }

    [Serializable]
    public class StationRecipe
    {
        public string inputName;
        public string outputName;
        public string burnedName;
        public CookingActionController.CutShape cutShape = CookingActionController.CutShape.StandardFish;
    }

    [Header("Station setup")]
    public StationType stationType;
    public ItemSpot itemSpot;
    public CookingActionController cookingActions;
    public Transform player;

    [Min(0.1f)]
    public float interactDistance = 2.5f;

    [Header("Legacy single-recipe fields")]
    [Tooltip("Kept for existing scene compatibility. Recipe lists below are used when populated.")]
    public string cuttingInputName = "fish";
    public string cuttingOutputName = "cut fish";
    public string fryerInputName = "cut fish";
    public string fryerOutputName = "fried fish";
    public string panInputName = "cut fish";
    public string panOutputName = "grilled fish";

    [Header("Station recipes")]
    public List<StationRecipe> cuttingRecipes = new List<StationRecipe>();
    public List<StationRecipe> fryerRecipes = new List<StationRecipe>();
    public List<StationRecipe> panRecipes = new List<StationRecipe>();

    [Header("Debug display")]
    public bool showDebugText = true;

    private bool actionRunning;
    private StationRecipe activeRecipe;
    private string lastMessage = "Place an item here, then press E.";
    public string LastMessage => lastMessage; // (Brandon) read by GameGuideHUD

    private void Awake()
    {
        if (itemSpot == null)
            itemSpot = GetComponent<ItemSpot>();

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (cookingActions == null)
            cookingActions = FindFirstObjectByType<CookingActionController>();

        EnsureRecipeDefaults();
    }

    private void Update()
    {
        if (player == null || itemSpot == null || cookingActions == null)
            return;

        if (actionRunning)
            CheckActionResult();

        if (Vector3.Distance(player.position, transform.position) > interactDistance)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame)
            return;

        if (actionRunning && stationType == StationType.Pan)
        {
            if (cookingActions.IsWaitingForShake)
            {
                cookingActions.SelectPanForShaking();
                lastMessage = "Pan selected. Shake the mouse now.";
            }
            else
            {
                cookingActions.TakePan();
            }

            return;
        }

        TryStartAction();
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

        StationRecipe recipe = FindRecipe(GetRecipesForStation(), itemSpot.CurrentItem.itemName);
        if (recipe == null)
        {
            lastMessage = "This ingredient cannot be used at this station.";
            return;
        }

        activeRecipe = recipe;
        cookingActions.SetActionAnchor(transform);

        switch (stationType)
        {
            case StationType.CuttingBoard:
                cookingActions.cutShape = recipe.cutShape;
                cookingActions.StartCutting(recipe.inputName);
                lastMessage = "Cutting started.";
                break;

            case StationType.Fryer:
                cookingActions.StartFrying(recipe.inputName);
                lastMessage = "Cooking started. Pick it up when ready.";
                break;

            case StationType.Pan:
                cookingActions.StartPanCooking(recipe.inputName);
                lastMessage = "Pan cooking started. Interact when SHAKE NOW appears.";
                break;
        }

        actionRunning = true;
    }

    private void CheckActionResult()
    {
        if (!cookingActions.ActionSucceeded && !cookingActions.ActionBurned)
            return;

        if (!itemSpot.HasItem || itemSpot.CurrentItem == null)
        {
            actionRunning = false;
            activeRecipe = null;
            cookingActions.ResetAction();
            return;
        }

        PickupItem item = itemSpot.CurrentItem;
        if (cookingActions.ActionSucceeded)
        {
            item.itemName = activeRecipe != null ? activeRecipe.outputName : item.itemName;
            lastMessage = "Complete. Press F to pick it up.";
        }
        else
        {
            item.itemName = activeRecipe != null ? activeRecipe.burnedName : "burned food";
            lastMessage = "Burned. Press F to remove it.";
        }

        actionRunning = false;
        activeRecipe = null;
        cookingActions.ResetAction();
    }

    // Called before PlayerCarry clears currentSpot. Fryer results resolve here.
    public bool TryPrepareItemForPickup(PickupItem item)
    {
        if (item == null || itemSpot == null || itemSpot.CurrentItem != item)
            return true;

        if (!actionRunning)
            return true;

        if (stationType != StationType.Fryer)
            return false;

        cookingActions.RemoveTimedItem();

        if (cookingActions.ActionSucceeded)
        {
            item.itemName = activeRecipe != null ? activeRecipe.outputName : item.itemName;
            lastMessage = "Cooking complete.";
        }
        else if (cookingActions.ActionBurned)
        {
            item.itemName = activeRecipe != null ? activeRecipe.burnedName : "burned food";
            lastMessage = "Burned food picked up.";
        }
        else
        {
            // Removing during white/yellow preserves the prepared input.
            item.itemName = activeRecipe != null ? activeRecipe.inputName : item.itemName;
            lastMessage = "Removed too early; the ingredient is not cooked.";
        }

        actionRunning = false;
        activeRecipe = null;
        cookingActions.ResetAction();
        return true;
    }

    private List<StationRecipe> GetRecipesForStation()
    {
        switch (stationType)
        {
            case StationType.CuttingBoard:
                return cuttingRecipes;
            case StationType.Fryer:
                return fryerRecipes;
            default:
                return panRecipes;
        }
    }

    private StationRecipe FindRecipe(List<StationRecipe> recipes, string itemName)
    {
        if (recipes == null)
            return null;

        foreach (StationRecipe recipe in recipes)
        {
            if (recipe != null && NamesMatch(recipe.inputName, itemName))
                return recipe;
        }

        return null;
    }

    private void EnsureRecipeDefaults()
    {
        if (cuttingRecipes.Count == 0)
        {
            cuttingRecipes.Add(new StationRecipe
            {
                inputName = "fish",
                outputName = "cut fish",
                burnedName = "burned fish",
                cutShape = CookingActionController.CutShape.StandardFish
            });
            cuttingRecipes.Add(new StationRecipe
            {
                inputName = "vegetable",
                outputName = "cut vegetable",
                burnedName = "burned vegetable",
                cutShape = CookingActionController.CutShape.VegetableSquare
            });
            cuttingRecipes.Add(new StationRecipe
            {
                inputName = "potato",
                outputName = "cut potato",
                burnedName = "burned potato",
                cutShape = CookingActionController.CutShape.LemonHalfCircle
            });
        }

        if (fryerRecipes.Count == 0)
        {
            fryerRecipes.Add(new StationRecipe { inputName = "cut fish", outputName = "fried fish", burnedName = "burned fish" });
            fryerRecipes.Add(new StationRecipe { inputName = "rice", outputName = "cooked rice", burnedName = "burned rice" });
            fryerRecipes.Add(new StationRecipe { inputName = "cut potato", outputName = "chips", burnedName = "burned potato" });
            fryerRecipes.Add(new StationRecipe { inputName = "cut vegetable", outputName = "cooked vegetable", burnedName = "burned vegetable" });
        }

        if (panRecipes.Count == 0)
        {
            panRecipes.Add(new StationRecipe { inputName = "cut fish", outputName = "grilled fish", burnedName = "burned fish" });
            panRecipes.Add(new StationRecipe { inputName = "cut vegetable", outputName = "cooked vegetable", burnedName = "burned vegetable" });
        }
    }

    private bool NamesMatch(string first, string second)
    {
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }

    private void OnGUI()
    {
        if (!showDebugText || player == null)
            return;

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
