using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * A one-item assembly bench for the prototype cooking loop.
 *
 * The bench can hold one item normally. If it already holds an ingredient,
 * placing a compatible second ingredient combines them into one PickupItem.
 *
 * Default combinations:
 *   tortilla + fried fish   -> fish taco
 *   tortilla + grilled fish -> fish taco
 *
 * Raw fish is intentionally not compatible with a tortilla.
 */
public class AssemblyStation : MonoBehaviour
{
    [Serializable]
    public class CombinationRule
    {
        public string firstIngredient = "tortilla";
        public string secondIngredient = "fried fish";
        public string resultName = "fish taco";
    }

    public ItemSpot itemSpot;

    public List<CombinationRule> combinations = new List<CombinationRule>
    {
        new CombinationRule
        {
            firstIngredient = "tortilla",
            secondIngredient = "fried fish",
            resultName = "fish taco"
        },
        new CombinationRule
        {
            firstIngredient = "tortilla",
            secondIngredient = "grilled fish",
            resultName = "fish taco"
        }
    };

    private void Awake()
    {
        if (itemSpot == null)
            itemSpot = GetComponent<ItemSpot>();

        if (itemSpot == null)
            itemSpot = GetComponentInChildren<ItemSpot>();
    }

    public bool TryPlaceOrCombine(PickupItem incomingItem)
    {
        if (incomingItem == null || itemSpot == null)
            return false;

        if (!itemSpot.HasItem)
            return itemSpot.Place(incomingItem);

        return TryCombine(incomingItem);
    }

    public bool TryCombine(PickupItem incomingItem)
    {
        if (incomingItem == null || itemSpot == null || !itemSpot.HasItem)
            return false;

        PickupItem existingItem = itemSpot.CurrentItem;
        CombinationRule rule = FindRule(existingItem.itemName, incomingItem.itemName);

        if (rule == null)
        {
            Debug.Log($"Cannot combine {existingItem.itemName} with {incomingItem.itemName}.", this);
            return false;
        }

        existingItem.itemName = rule.resultName;
        existingItem.transform.position = itemSpot.transform.position + Vector3.up * itemSpot.placeHeight;
        existingItem.transform.rotation = Quaternion.identity;

        Debug.Log($"Combined ingredients into {rule.resultName}.", this);
        Destroy(incomingItem.gameObject);
        return true;
    }

    private CombinationRule FindRule(string firstName, string secondName)
    {
        foreach (CombinationRule rule in combinations)
        {
            if (rule == null)
                continue;

            bool forwardMatch = NamesMatch(rule.firstIngredient, firstName) &&
                                NamesMatch(rule.secondIngredient, secondName);
            bool reverseMatch = NamesMatch(rule.firstIngredient, secondName) &&
                                NamesMatch(rule.secondIngredient, firstName);

            if (forwardMatch || reverseMatch)
                return rule;
        }

        return null;
    }

    private bool NamesMatch(string first, string second)
    {
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }
}

