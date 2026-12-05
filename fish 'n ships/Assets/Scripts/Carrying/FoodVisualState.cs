using UnityEngine;

// FISH AND SHIPS (Brandon) - added automatically by FoodModelLibrary.
// Remembers which food model an item is currently showing.
public class FoodVisualState : MonoBehaviour
{
    [HideInInspector] public string appliedName;
    [HideInInspector] public GameObject currentModel;
}
