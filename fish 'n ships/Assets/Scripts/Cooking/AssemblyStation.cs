using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * Assembly bench for open tacos and open sushi.
 *
 * Taco ingredients can be added in any order:
 *   tortilla, fried fish or grilled fish, cooked rice
 *
 * Sushi ingredients can be added in any order:
 *   cut fish, cooked rice, cooked vegetable, seaweed
 *
 * Once the complete ingredient set is present, the item remains an open taco
 * or open sushi until the player presses E at this station to roll it.
 */
public class AssemblyStation : MonoBehaviour
{
    public enum OpenDishType
    {
        None,
        Taco,
        Sushi,
        GrilledFishRice,
        TacoCandidate
    }

    [Serializable]
    public class CombinationRule
    {
        public string firstIngredient;
        public string secondIngredient;
        public string resultName;
    }

    public ItemSpot itemSpot;
    public CookingActionController cookingActions;
    public Transform player;

    [Min(0.1f)]
    public float interactDistance = 2.5f;

    public bool showDebugText = true;

    [Header("Non-dish combinations")]
    public List<CombinationRule> combinations = new List<CombinationRule>
    {
        new CombinationRule
        {
            firstIngredient = "fried fish",
            secondIngredient = "chips",
            resultName = "fried fish and chips"
        },
        new CombinationRule
        {
            firstIngredient = "grilled fish",
            secondIngredient = "cooked rice",
            resultName = "grilled fish with rice"
        },
        new CombinationRule
        {
            firstIngredient = "grilled fish",
            secondIngredient = "cooked vegetable",
            resultName = "grilled fish with vegetables"
        }
    };

    private bool rolling;
    private OpenDishType rollingDish = OpenDishType.None;
    private string lastMessage = "Place ingredients here.";
    public string LastMessage => lastMessage; // (Brandon) read by GameGuideHUD

    private static readonly HashSet<string> TacoIngredients = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "tortilla",
        "fried fish",
        "grilled fish",
        "cooked rice"
    };

    private static readonly HashSet<string> SushiIngredients = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "cut fish",
        "cooked rice",
        "cooked vegetable",
        "seaweed"
    };

    private void Awake()
    {
        if (itemSpot == null)
            itemSpot = GetComponent<ItemSpot>();

        if (itemSpot == null)
            itemSpot = GetComponentInChildren<ItemSpot>();

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (cookingActions == null)
            cookingActions = FindFirstObjectByType<CookingActionController>();

        EnsureNonDishDefaults();
    }

    private void EnsureNonDishDefaults()
    {
        AddRuleIfMissing("fried fish", "chips", "fried fish and chips");
        AddRuleIfMissing("grilled fish", "cooked rice", "grilled fish with rice");
        AddRuleIfMissing("grilled fish", "cooked vegetable", "grilled fish with vegetables");
    }

    private void AddRuleIfMissing(string first, string second, string result)
    {
        foreach (CombinationRule rule in combinations)
        {
            if (rule != null &&
                NamesMatch(rule.firstIngredient, first) &&
                NamesMatch(rule.secondIngredient, second) &&
                NamesMatch(rule.resultName, result))
            {
                return;
            }
        }

        combinations.Add(new CombinationRule
        {
            firstIngredient = first,
            secondIngredient = second,
            resultName = result
        });
    }

    private void Update()
    {
        if (itemSpot == null || cookingActions == null)
            return;

        if (rolling)
        {
            CheckRollingResult();
            return;
        }

        if (player == null || Vector3.Distance(player.position, transform.position) > interactDistance)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame && CanStartRolling())
        {
            rolling = true;
            rollingDish = GetOpenDishType(itemSpot.CurrentItem);
            cookingActions.SetActionAnchor(transform);
            cookingActions.StartAssemblyRolling(
                rollingDish == OpenDishType.Sushi
                    ? CookingActionController.AssemblyDish.Sushi
                    : CookingActionController.AssemblyDish.Taco);
            lastMessage = "Rolling started.";
        }
    }

    public bool CanPickUpItem()
    {
        return !rolling;
    }

    public bool TryPlaceOrCombine(PickupItem incomingItem)
    {
        if (rolling || incomingItem == null || itemSpot == null)
            return false;

        if (!itemSpot.HasItem)
            return itemSpot.Place(incomingItem);

        return TryCombine(incomingItem);
    }

    public bool TryCombine(PickupItem incomingItem)
    {
        if (rolling || incomingItem == null || itemSpot == null || !itemSpot.HasItem)
            return false;

        PickupItem existingItem = itemSpot.CurrentItem;
        List<string> combinedIngredients = GetIngredients(existingItem);
        List<string> incomingIngredients = GetIngredients(incomingItem);

        foreach (string ingredient in incomingIngredients)
        {
            if (ContainsIngredient(combinedIngredients, ingredient))
                return false;

            combinedIngredients.Add(ingredient);
        }

        OpenDishType dishType = DetermineDishType(combinedIngredients, existingItem.assemblyType);
        if (dishType != OpenDishType.None)
        {
            existingItem.assemblyType = dishType.ToString();
            existingItem.assemblyIngredients = combinedIngredients;
            if (dishType == OpenDishType.Taco)
                existingItem.itemName = "open taco";
            else if (dishType == OpenDishType.Sushi)
                existingItem.itemName = "open sushi";
            else if (dishType == OpenDishType.GrilledFishRice)
                existingItem.itemName = "grilled fish with rice";
            else
                existingItem.itemName = "taco filling";
            Destroy(incomingItem.gameObject);
            return true;
        }

        CombinationRule rule = FindRule(existingItem.itemName, incomingItem.itemName);
        if (rule == null)
            return false;

        existingItem.itemName = rule.resultName;
        existingItem.assemblyType = string.Empty;
        existingItem.assemblyIngredients.Clear();
        existingItem.transform.rotation = Quaternion.identity;
        itemSpot.RefreshPositions(); // (Brandon) sit the dish on top of the counter
        Destroy(incomingItem.gameObject);
        return true;
    }

    private bool CanStartRolling()
    {
        if (itemSpot == null || !itemSpot.HasItem)
            return false;

        PickupItem item = itemSpot.CurrentItem;
        OpenDishType dishType = GetOpenDishType(item);
        if (dishType == OpenDishType.None)
            return false;

        List<string> ingredients = GetIngredients(item);
        return dishType == OpenDishType.Taco
            ? HasTacoIngredients(ingredients)
            : HasSushiIngredients(ingredients);
    }

    private void CheckRollingResult()
    {
        if (!cookingActions.ActionSucceeded && !cookingActions.ActionBurned)
            return;

        if (itemSpot == null || !itemSpot.HasItem || itemSpot.CurrentItem == null)
        {
            rolling = false;
            rollingDish = OpenDishType.None;
            cookingActions.ResetAction();
            return;
        }

        PickupItem item = itemSpot.CurrentItem;
        item.itemName = cookingActions.ActionSucceeded
            ? (rollingDish == OpenDishType.Taco ? "fish taco" : "sushi")
            : "burned dish";
        item.assemblyType = string.Empty;
        item.assemblyIngredients.Clear();

        lastMessage = cookingActions.ActionSucceeded
            ? "Complete. Press F to pick it up."
            : "Burned. Press F to remove it.";

        rolling = false;
        rollingDish = OpenDishType.None;
        cookingActions.ResetAction();
    }

    private OpenDishType DetermineDishType(List<string> ingredients, string existingAssemblyType)
    {
        if (string.Equals(existingAssemblyType, nameof(OpenDishType.Taco), StringComparison.OrdinalIgnoreCase))
            return AreAllAllowed(ingredients, TacoIngredients) ? OpenDishType.Taco : OpenDishType.None;

        if (string.Equals(existingAssemblyType, nameof(OpenDishType.Sushi), StringComparison.OrdinalIgnoreCase))
            return AreAllAllowed(ingredients, SushiIngredients) ? OpenDishType.Sushi : OpenDishType.None;

        // A tortilla is what makes a taco. A grilled fish/rice combination
        // remains its own recipe until a tortilla is added later.
        if ((string.Equals(existingAssemblyType, nameof(OpenDishType.GrilledFishRice), StringComparison.OrdinalIgnoreCase) ||
             string.Equals(existingAssemblyType, nameof(OpenDishType.TacoCandidate), StringComparison.OrdinalIgnoreCase)) &&
            ContainsIngredient(ingredients, "tortilla") &&
            AreAllAllowed(ingredients, TacoIngredients))
        {
            return OpenDishType.Taco;
        }

        bool tacoPossible = AreAllAllowed(ingredients, TacoIngredients) &&
                            ContainsIngredient(ingredients, "tortilla");
        bool sushiPossible = AreAllAllowed(ingredients, SushiIngredients);

        if (tacoPossible && !sushiPossible)
            return OpenDishType.Taco;

        if (sushiPossible && !tacoPossible)
            return OpenDishType.Sushi;

        if (!ContainsIngredient(ingredients, "tortilla") &&
            ContainsIngredient(ingredients, "grilled fish") &&
            ContainsIngredient(ingredients, "cooked rice"))
        {
            return OpenDishType.GrilledFishRice;
        }

        // Preserve a partial taco filling without calling it a taco yet.
        if (AreAllAllowed(ingredients, TacoIngredients) &&
            ContainsIngredient(ingredients, "cooked rice"))
        {
            return OpenDishType.TacoCandidate;
        }

        return OpenDishType.None;
    }

    private bool HasTacoIngredients(List<string> ingredients)
    {
        return ContainsIngredient(ingredients, "tortilla") &&
               ContainsIngredient(ingredients, "cooked rice") &&
               (ContainsIngredient(ingredients, "fried fish") ||
                ContainsIngredient(ingredients, "grilled fish"));
    }

    private bool HasSushiIngredients(List<string> ingredients)
    {
        return ContainsIngredient(ingredients, "cut fish") &&
               ContainsIngredient(ingredients, "cooked rice") &&
               ContainsIngredient(ingredients, "cooked vegetable") &&
               ContainsIngredient(ingredients, "seaweed");
    }

    private OpenDishType GetOpenDishType(PickupItem item)
    {
        if (item == null)
            return OpenDishType.None;

        if (string.Equals(item.assemblyType, nameof(OpenDishType.Taco), StringComparison.OrdinalIgnoreCase))
            return OpenDishType.Taco;

        if (string.Equals(item.assemblyType, nameof(OpenDishType.Sushi), StringComparison.OrdinalIgnoreCase))
            return OpenDishType.Sushi;

        if (NamesMatch(item.itemName, "open taco"))
            return OpenDishType.Taco;

        if (NamesMatch(item.itemName, "open sushi"))
            return OpenDishType.Sushi;

        return OpenDishType.None;
    }

    private List<string> GetIngredients(PickupItem item)
    {
        if (item.assemblyIngredients != null && item.assemblyIngredients.Count > 0)
            return new List<string>(item.assemblyIngredients);

        return new List<string> { item.itemName };
    }

    private bool AreAllAllowed(List<string> ingredients, HashSet<string> allowed)
    {
        if (ingredients.Count < 2)
            return false;

        foreach (string ingredient in ingredients)
        {
            if (!allowed.Contains(ingredient))
                return false;
        }

        return true;
    }

    private bool ContainsIngredient(List<string> ingredients, string target)
    {
        foreach (string ingredient in ingredients)
        {
            if (NamesMatch(ingredient, target))
                return true;
        }

        return false;
    }

    private CombinationRule FindRule(string firstName, string secondName)
    {
        foreach (CombinationRule rule in combinations)
        {
            if (rule == null)
                continue;

            bool forward = NamesMatch(rule.firstIngredient, firstName) &&
                           NamesMatch(rule.secondIngredient, secondName);
            bool reverse = NamesMatch(rule.firstIngredient, secondName) &&
                           NamesMatch(rule.secondIngredient, firstName);

            if (forward || reverse)
                return rule;
        }

        return null;
    }

    private bool NamesMatch(string first, string second)
    {
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }

    private void OnGUI()
    {
        if (!showDebugText || player == null || rolling)
            return;

        if (Vector3.Distance(player.position, transform.position) <= interactDistance && CanStartRolling())
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(0f, Screen.height - 115f, Screen.width, 35f),
                "Assembly complete: Press E to roll", style);
        }
    }
}
