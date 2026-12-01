using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * FISH AND SHIPS - ORDER GENERATION NOTES
 *
 * Dish categories and required actions:
 *
 * Sushi (fish, rice, veggie, seaweed wrap)
 *   - Cut fish
 *   - Cut veggie
 *   - Cook rice
 *   - Wrap everything together
 *
 * Fried fish and optional chips (fish, potatoes, lemon)
 *   - Cut fish
 *   - Fry fish
 *   - Cut potatoes
 *   - Cut lemon
 *   - Fry potatoes
 *   - Combine
 *
 * Grilled fish (fish, either veggie or rice side)
 *   - Cut fish
 *   - Grill fish
 *   - Cut veggie OR cook rice
 *   - Cook veggie when a veggie side is selected
 *
 * Fish tacos (fish, tortilla, rice, lemon)
 *   - Cut fish
 *   - Grill fish
 *   - Cook rice
 *   - Cut lemon
 *   - Combine in tortilla
 *
 * Recipe generation:
 *   - Orders are generated when the customer is clicked.
 *   - There is an 80% chance to choose an ingredient that has already been
 *     caught and a 20% chance to choose one that has not been caught yet.
 *   - Within the selected caught/not-caught group, fish are weighted by their
 *     catch chance. For example, cod at 20 and salmon at 30 gives cod a 20/50
 *     chance and salmon a 30/50 chance when both are in the selected group.
 *   - Fish types, vegetables, prices, and exact probabilities are intentionally
 *     inspector-configurable because the final values are not decided yet.
 *   - Prices fluctuate using the dish base price plus the selected ingredient
 *     price modifiers. Optional chips add their own price modifier.
 *
 * Tip timer:
 *   - The tip starts at 50% of the order price.
 *   - It decreases linearly from 50% to 15% during the first 2 minutes.
 *   - It stays at 15% for 1 minute.
 *   - It decreases linearly from 15% to 0% during the next 1 minute.
 *   - It stays at 0% for 1 minute, then the customer leaves.
 *   - The timer is invisible to the player; it is only used to calculate the
 *     current tip and when the customer leaves.
 *
 * This script only creates and displays orders. It does not yet implement the
 * cooking QTEs, carrying, fishing, or order completion.
 */

public class OrderRandomizer : MonoBehaviour
{
    public enum DishType
    {
        Sushi,
        FriedFish,
        GrilledFish,
        FishTacos
    }

    public enum IngredientKind
    {
        Fish,
        Vegetable,
        Rice,
        Potato,
        Lemon,
        Tortilla,
        Seaweed
    }

    [Serializable]
    public class IngredientDefinition
    {
        public string ingredientName;
        public IngredientKind kind;

        [Tooltip("Used for weighted random selection. Larger values are more likely.")]
        [Min(0f)]
        public float catchChance = 1f;

        [Tooltip("Added to the order price. Final prices can be tuned later.")]
        public float priceModifier = 0f;

        [Tooltip("Fishing should set this to true when this ingredient has been caught.")]
        public bool hasBeenCaught;
    }

    [Serializable]
    public class DishPrice
    {
        public DishType dishType;
        [Min(0f)] public float basePrice = 10f;
    }

    [Serializable]
    public class GeneratedOrder
    {
        public DishType dishType;
        public IngredientDefinition fish;
        public IngredientDefinition vegetable;
        public bool usesRice;
        public bool includesChips;
        public string displayText;
        public float basePrice;
        public float finalPrice;
    }

    [Header("Ingredient pools")]
    [Tooltip("Add all fish here. Fishing can update hasBeenCaught at runtime.")]
    public List<IngredientDefinition> fishTypes = new List<IngredientDefinition>();
    public List<IngredientDefinition> vegetables = new List<IngredientDefinition>();
    [Tooltip("Add rice, potatoes, lemons, tortillas, and seaweed here.")]
    public List<IngredientDefinition> otherIngredients = new List<IngredientDefinition>();

    [Header("Dish settings")]
    public List<DishPrice> dishPrices = new List<DishPrice>();
    [Range(0f, 1f)] public float caughtIngredientChance = 0.8f;
    [Range(0f, 1f)] public float friedFishIncludesChipsChance = 0.5f;
    [Range(0f, 1f)] public float grilledFishUsesRiceChance = 0.5f;

    [Header("Tip timer")]
    [Min(0f)] public float firstTipPhaseSeconds = 120f;
    [Min(0f)] public float middleTipPhaseSeconds = 60f;
    [Min(0f)] public float finalTipPhaseSeconds = 60f;
    [Min(0f)] public float zeroTipPhaseSeconds = 60f;
    [Range(0f, 1f)] public float maximumTipPercent = 0.5f;
    [Range(0f, 1f)] public float middleTipPercent = 0.15f;

    [Header("Display")]
    public bool generateOrderOnStart;
    public bool hideOrderAfterCustomerLeaves = true;
    public Color paperColor = new Color(1f, 0.93f, 0.7f, 1f);

    private GeneratedOrder currentOrder;
    private float orderAgeSeconds;
    private bool orderActive;
    private bool customerHasLeft;

    public GeneratedOrder CurrentOrder => currentOrder;
    public bool HasActiveOrder => orderActive;
    public float CurrentTipPercent => GetTipPercent(orderAgeSeconds);
    public float CurrentTipAmount => currentOrder == null ? 0f : currentOrder.finalPrice * CurrentTipPercent;

    private void Start()
    {
        if (generateOrderOnStart)
        {
            GenerateOrder();
        }
    }

    private void Update()
    {
        if (!orderActive || currentOrder == null)
        {
            return;
        }

        orderAgeSeconds += Time.deltaTime;

        if (orderAgeSeconds >= TotalTipTimerSeconds)
        {
            LeaveCustomer();
        }
    }

    // Requires a Collider on the customer and a camera viewing the customer.
    private void OnMouseDown()
    {
        GenerateOrder();
    }

    public void GenerateOrder()
    {
        if (fishTypes == null || fishTypes.Count == 0)
        {
            Debug.LogWarning("OrderRandomizer needs at least one fish type.", this);
            return;
        }

        DishType selectedDish = (DishType)UnityEngine.Random.Range(0, Enum.GetValues(typeof(DishType)).Length);
        currentOrder = BuildOrder(selectedDish);
        orderAgeSeconds = 0f;
        orderActive = true;
        customerHasLeft = false;

        Debug.Log($"New order: {currentOrder.displayText} | Price: ${currentOrder.finalPrice:0.00}", this);
    }

    private GeneratedOrder BuildOrder(DishType dishType)
    {
        GeneratedOrder order = new GeneratedOrder
        {
            dishType = dishType,
            fish = SelectFishByCaughtStatus()
        };

        order.basePrice = GetBasePrice(dishType);

        switch (dishType)
        {
            case DishType.Sushi:
                order.vegetable = SelectVegetable();
                order.usesRice = true;
                order.displayText = $"SUSHI\nFish: {NameOf(order.fish)}\nVeggie: {NameOf(order.vegetable)}\nRice\nSeaweed wrap";
                break;

            case DishType.FriedFish:
                order.includesChips = UnityEngine.Random.value < friedFishIncludesChipsChance;
                order.displayText = $"FRIED FISH{(order.includesChips ? " AND CHIPS" : "")}\nFish: {NameOf(order.fish)}\nLemon";
                if (order.includesChips)
                {
                    order.displayText += "\nPotatoes";
                }
                break;

            case DishType.GrilledFish:
                order.usesRice = UnityEngine.Random.value < grilledFishUsesRiceChance;
                if (order.usesRice)
                {
                    order.displayText = $"GRILLED FISH\nFish: {NameOf(order.fish)}\nRice side";
                }
                else
                {
                    order.vegetable = SelectVegetable();
                    order.displayText = $"GRILLED FISH\nFish: {NameOf(order.fish)}\nVeggie side: {NameOf(order.vegetable)}";
                }
                break;

            case DishType.FishTacos:
                order.usesRice = true;
                order.displayText = $"FISH TACOS\nFish: {NameOf(order.fish)}\nTortilla\nRice\nLemon";
                break;
        }

        order.finalPrice = CalculatePrice(order);
        return order;
    }

    private IngredientDefinition SelectFishByCaughtStatus()
    {
        bool chooseCaught = UnityEngine.Random.value < caughtIngredientChance;
        List<IngredientDefinition> selectedPool = new List<IngredientDefinition>();

        foreach (IngredientDefinition fish in fishTypes)
        {
            if (fish != null && fish.hasBeenCaught == chooseCaught)
            {
                selectedPool.Add(fish);
            }
        }

        // If the requested 80/20 group is empty, use the other group so an order
        // can still be generated early in the game.
        if (selectedPool.Count == 0)
        {
            foreach (IngredientDefinition fish in fishTypes)
            {
                if (fish != null)
                {
                    selectedPool.Add(fish);
                }
            }
        }

        return SelectWeighted(selectedPool);
    }

    private IngredientDefinition SelectVegetable()
    {
        if (vegetables == null || vegetables.Count == 0)
        {
            return null;
        }

        return vegetables[UnityEngine.Random.Range(0, vegetables.Count)];
    }

    private IngredientDefinition SelectWeighted(List<IngredientDefinition> pool)
    {
        if (pool == null || pool.Count == 0)
        {
            return null;
        }

        float totalWeight = 0f;
        foreach (IngredientDefinition ingredient in pool)
        {
            totalWeight += Mathf.Max(0f, ingredient.catchChance);
        }

        if (totalWeight <= 0f)
        {
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        float roll = UnityEngine.Random.value * totalWeight;
        foreach (IngredientDefinition ingredient in pool)
        {
            roll -= Mathf.Max(0f, ingredient.catchChance);
            if (roll <= 0f)
            {
                return ingredient;
            }
        }

        return pool[pool.Count - 1];
    }

    private float CalculatePrice(GeneratedOrder order)
    {
        float price = order.basePrice;
        price += PriceOf(order.fish);
        price += PriceOf(order.vegetable);

        if (order.usesRice)
        {
            price += FindIngredientPrice(IngredientKind.Rice);
        }

        if (order.includesChips)
        {
            price += FindIngredientPrice(IngredientKind.Potato);
        }

        price += FindIngredientPrice(IngredientKind.Lemon);
        price += FindIngredientPrice(IngredientKind.Tortilla) * (order.dishType == DishType.FishTacos ? 1f : 0f);
        price += FindIngredientPrice(IngredientKind.Seaweed) * (order.dishType == DishType.Sushi ? 1f : 0f);
        return Mathf.Max(0f, price);
    }

    private float GetBasePrice(DishType dishType)
    {
        if (dishPrices != null)
        {
            foreach (DishPrice price in dishPrices)
            {
                if (price != null && price.dishType == dishType)
                {
                    return price.basePrice;
                }
            }
        }

        return 10f;
    }

    private float FindIngredientPrice(IngredientKind kind)
    {
        List<IngredientDefinition>[] sources = { fishTypes, vegetables, otherIngredients };
        foreach (List<IngredientDefinition> source in sources)
        {
            if (source == null) continue;

            foreach (IngredientDefinition ingredient in source)
            {
                if (ingredient != null && ingredient.kind == kind)
                {
                    return ingredient.priceModifier;
                }
            }
        }

        return 0f;
    }

    private float PriceOf(IngredientDefinition ingredient)
    {
        return ingredient == null ? 0f : ingredient.priceModifier;
    }

    private string NameOf(IngredientDefinition ingredient)
    {
        return ingredient == null || string.IsNullOrWhiteSpace(ingredient.ingredientName)
            ? "Any"
            : ingredient.ingredientName;
    }

    private float TotalTipTimerSeconds => firstTipPhaseSeconds + middleTipPhaseSeconds + finalTipPhaseSeconds + zeroTipPhaseSeconds;

    private float GetTipPercent(float elapsedSeconds)
    {
        if (elapsedSeconds <= firstTipPhaseSeconds)
        {
            return Mathf.Lerp(maximumTipPercent, middleTipPercent, elapsedSeconds / Mathf.Max(0.01f, firstTipPhaseSeconds));
        }

        elapsedSeconds -= firstTipPhaseSeconds;
        if (elapsedSeconds <= middleTipPhaseSeconds)
        {
            return middleTipPercent;
        }

        elapsedSeconds -= middleTipPhaseSeconds;
        if (elapsedSeconds <= finalTipPhaseSeconds)
        {
            return Mathf.Lerp(middleTipPercent, 0f, elapsedSeconds / Mathf.Max(0.01f, finalTipPhaseSeconds));
        }

        return 0f;
    }

    public void CompleteOrder()
    {
        if (!orderActive || currentOrder == null)
        {
            return;
        }

        float earnings = currentOrder.finalPrice + CurrentTipAmount;
        Debug.Log($"Order completed for ${earnings:0.00} ({CurrentTipPercent:P0} tip).", this);
        orderActive = false;
    }

    private void LeaveCustomer()
    {
        orderActive = false;
        customerHasLeft = true;
        Debug.Log("Customer left without receiving the order.", this);

        if (hideOrderAfterCustomerLeaves)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnGUI()
    {
        if (!orderActive || currentOrder == null || customerHasLeft)
        {
            return;
        }

        GUIStyle paperStyle = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 18,
            normal = { textColor = Color.black }
        };

        GUIStyle priceStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.LowerRight,
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        Color previousColor = GUI.backgroundColor;
        GUI.backgroundColor = paperColor;
        GUI.Box(new Rect(Screen.width - 330f, 20f, 300f, 180f), currentOrder.displayText, paperStyle);
        GUI.backgroundColor = previousColor;

        GUI.Label(new Rect(Screen.width - 300f, Screen.height - 70f, 270f, 50f), $"${currentOrder.finalPrice:0.00}", priceStyle);
    }
}
