using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * FISH AND SHIPS - FOOD MODELS (Brandon)
 *
 * Makes every PickupItem LOOK like what it is, and changes the look when the
 * item changes (fish -> cut fish -> fried fish, potato -> chips, etc.).
 *
 * How it works:
 *   - Each entry says "items named X use model Y" (plus a size and color tint).
 *   - It keeps checking every item's itemName. When the name changes (because
 *     a cooking station renamed it), it swaps in the matching model.
 *   - Names that start with "burned " use the normal model but turned dark.
 *   - Names with no entry keep their current look.
 *
 * Setup:
 *   Create an empty GameObject in the scene, Add Component -> FoodModelLibrary.
 *   The list fills itself with the Kenney food models. Tweak Scale per entry if
 *   something looks too big/small. Right-click the component title ->
 *   "Fill Default Food Models" to reset the list.
 */
public class FoodModelLibrary : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public string itemName;
        public GameObject model;
        [Tooltip("Size of the model")]
        public float scale = 3f;
        [Tooltip("Color multiplied onto the model (white = original colors)")]
        public Color tint = Color.white;
    }

    public List<Entry> entries = new List<Entry>();

    [Tooltip("Color used for anything whose name starts with 'burned '")]
    public Color burnedTint = new Color(0.18f, 0.13f, 0.1f);

    [Tooltip("How often (seconds) to check for items that changed")]
    public float checkInterval = 0.15f;

    private float nextCheck;

    void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + checkInterval;

        foreach (PickupItem item in FindObjectsByType<PickupItem>(FindObjectsSortMode.None))
        {
            Apply(item);
        }
    }

    void Apply(PickupItem item)
    {
        FoodVisualState state = item.GetComponent<FoodVisualState>();
        if (state == null) state = item.gameObject.AddComponent<FoodVisualState>();

        string name = (item.itemName ?? "").Trim();
        if (state.appliedName == name) return;
        state.appliedName = name;

        Color tint = Color.white;
        Entry entry = Find(name);
        if (entry == null && name.StartsWith("burned ", StringComparison.OrdinalIgnoreCase))
        {
            // "burned fish" -> fish model, darkened. "burned food" -> fish bones.
            entry = Find(name.Substring(7)) ?? Find("burned food");
            tint = burnedTint;
        }
        if (entry == null || entry.model == null) return; // keep current look

        tint *= entry.tint;
        ShowModel(item, state, entry, tint);
    }

    Entry Find(string name)
    {
        foreach (Entry e in entries)
        {
            if (e != null && string.Equals(e.itemName, name, StringComparison.OrdinalIgnoreCase))
                return e;
        }
        return null;
    }

    void ShowModel(PickupItem item, FoodVisualState state, Entry entry, Color tint)
    {
        // Remove the previous food model
        if (state.currentModel != null) Destroy(state.currentModel);

        // Hide the placeholder shape (the item's own renderers), keep its collider
        foreach (Renderer r in item.GetComponentsInChildren<Renderer>(true))
        {
            if (state.currentModel != null && r.transform.IsChildOf(state.currentModel.transform)) continue;
            r.enabled = false;
        }

        GameObject model = Instantiate(entry.model, item.transform);
        model.name = "FoodModel (" + entry.itemName + ")";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        // Undo any stretching from the parent (e.g. a squashed sphere placeholder)
        Vector3 parentScale = item.transform.lossyScale;
        model.transform.localScale = new Vector3(
            entry.scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
            entry.scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
            entry.scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));

        // The model is just for looks: no colliders or physics on it
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);

        // Tint
        Renderer[] modelRenderers = model.GetComponentsInChildren<Renderer>(true);
        if (tint != Color.white)
        {
            foreach (Renderer r in modelRenderers)
            {
                foreach (Material m in r.materials)
                {
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
                    else if (m.HasProperty("_Color")) m.color *= tint;
                }
            }
        }

        // Sit the model's bottom on the bottom of the item's collider
        Collider itemCollider = item.GetComponent<Collider>();
        if (itemCollider != null && modelRenderers.Length > 0)
        {
            bool wasEnabled = itemCollider.enabled;
            itemCollider.enabled = true;
            Physics.SyncTransforms();
            float colliderBottom = itemCollider.bounds.min.y;
            itemCollider.enabled = wasEnabled;

            Bounds b = modelRenderers[0].bounds;
            foreach (Renderer r in modelRenderers) b.Encapsulate(r.bounds);
            model.transform.position += Vector3.up * (colliderBottom - b.min.y);
        }

        state.currentModel = model;
    }

#if UNITY_EDITOR
    // Runs when the component is first added
    void Reset() => FillDefaults();

    [ContextMenu("Fill Default Food Models")]
    void FillDefaults()
    {
        const string K = "Assets/3D_Models/kenney_food-kit/Models/FBX format/";
        Color fried = new Color(1f, 0.75f, 0.4f);
        Color grilled = new Color(0.7f, 0.5f, 0.35f);
        Color potato = new Color(0.8f, 0.6f, 0.38f);
        Color seaweed = new Color(0.15f, 0.35f, 0.15f);

        entries = new List<Entry>
        {
            // Raw ingredients
            E("fish", K + "fish.fbx", 3f, Color.white),
            E("rice", K + "rice-ball.fbx", 5f, Color.white),
            E("potato", K + "egg.fbx", 3f, potato),
            E("vegetable", K + "carrot.fbx", 3f, Color.white),
            E("tortilla", K + "pancakes.fbx", 2.5f, new Color(1f, 0.9f, 0.7f)),
            E("seaweed", K + "pancakes.fbx", 2.5f, seaweed),

            // Prepared / cooked
            E("cut fish", K + "sushi-salmon.fbx", 3f, Color.white),
            E("fried fish", K + "fish.fbx", 3f, fried),
            E("grilled fish", K + "fish.fbx", 3f, grilled),
            E("cooked rice", K + "bowl-cereal.fbx", 2.5f, Color.white),
            E("cut potato", K + "egg-half.fbx", 3f, potato),
            E("chips", K + "fries.fbx", 3f, Color.white),
            E("cut vegetable", K + "onion-half.fbx", 3f, new Color(1f, 0.6f, 0.3f)),
            E("cooked vegetable", K + "broccoli.fbx", 3f, Color.white),

            // Combined dishes
            E("taco filling", K + "taco.fbx", 3f, Color.white),
            E("open taco", K + "taco.fbx", 3f, Color.white),
            E("fish taco", K + "taco.fbx", 3f, Color.white),
            E("open sushi", K + "maki-vegetable.fbx", 3f, Color.white),
            E("sushi", K + "maki-vegetable.fbx", 3f, Color.white),
            E("fried fish and chips", K + "fries.fbx", 3f, fried),
            E("grilled fish with rice", K + "plate-dinner.fbx", 2.5f, Color.white),
            E("grilled fish with vegetables", K + "plate-dinner.fbx", 2.5f, Color.white),

            // Burned leftovers (other "burned X" names reuse X's model, darkened)
            E("burned food", K + "fish-bones.fbx", 3f, Color.white),
            E("burned dish", K + "fish-bones.fbx", 3f, Color.white),
        };

        int missing = 0;
        foreach (Entry e in entries) if (e.model == null) missing++;
        Debug.Log("FoodModelLibrary: filled " + entries.Count + " entries" +
                  (missing > 0 ? " (" + missing + " models not found)" : ""), this);
    }

    static Entry E(string name, string path, float scale, Color tint)
    {
        return new Entry
        {
            itemName = name,
            model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path),
            scale = scale,
            tint = tint
        };
    }
#endif
}

