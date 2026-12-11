using UnityEngine;

/*
 * FISH AND SHIPS - SHIP LANTERNS (Brandon)
 *
 * Adds a second (and third) type of lighting next to the sun:
 *   - POINT LIGHTS: warm hanging lanterns around the deck that flicker and sway
 *   - SPOT LIGHT (optional): a cone of light on the customer serving area
 *
 * Setup: create an empty GameObject in the MIDDLE of the deck, Add Component ->
 * ShipLanterns. Set Deck Size to roughly the deck's width/length. Lanterns are
 * placed automatically at the corners (+ the middle of each long side).
 * Drag the CustomerSpawner into Spotlight Target for the serving-area spotlight.
 */
public class ShipLanterns : MonoBehaviour
{
    [Header("Lanterns (point lights)")]
    [Tooltip("Lantern model (filled in automatically). Leave empty for lights only.")]
    public GameObject lanternModel;
    [Tooltip("Measure the wooden deck (children of 'Floor') and hang lanterns just inside its edges")]
    public bool fitToDeck = true;
    [Tooltip("How far in from the deck edge the lanterns hang (when Fit To Deck is on)")]
    public float edgeInset = 0.6f;
    [Tooltip("Width (X) and length (Z) of the area to put lanterns around (used when Fit To Deck is off)")]
    public Vector2 deckSize = new Vector2(14f, 14f);
    public float lanternHeight = 2.6f;
    public float lanternSize = 0.7f;
    public bool addSideLanterns = true;
    public Color lanternColor = new Color(1f, 0.65f, 0.3f);
    public float lanternIntensity = 3f;
    public float lanternRange = 7f;

    [Header("Spotlight on the serving area")]
    public Transform spotlightTarget;
    public Color spotColor = new Color(1f, 0.95f, 0.8f);
    public float spotIntensity = 15f;
    public float spotHeight = 7f;
    public float spotAngle = 45f;

    [Header("Mood")]
    [Tooltip("Dim the sun a bit so the lanterns stand out (evening look)")]
    public bool dimTheSun = true;
    [Range(0f, 2f)] public float sunIntensity = 0.6f;

    void Start()
    {
        if (dimTheSun) DimSun();

        Vector3 c = transform.position;
        if (fitToDeck && TryGetDeckBounds(out Bounds deck))
        {
            deckSize = new Vector2(deck.size.x - edgeInset * 2f, deck.size.z - edgeInset * 2f);
            c = new Vector3(deck.center.x, deck.max.y, deck.center.z);
        }
        float hx = deckSize.x / 2f, hz = deckSize.y / 2f;
        PlaceLantern(c + new Vector3(-hx, 0f, -hz));
        PlaceLantern(c + new Vector3(hx, 0f, -hz));
        PlaceLantern(c + new Vector3(-hx, 0f, hz));
        PlaceLantern(c + new Vector3(hx, 0f, hz));
        if (addSideLanterns)
        {
            if (deckSize.y >= deckSize.x)
            {
                PlaceLantern(c + new Vector3(-hx, 0f, 0f));
                PlaceLantern(c + new Vector3(hx, 0f, 0f));
            }
            else
            {
                PlaceLantern(c + new Vector3(0f, 0f, -hz));
                PlaceLantern(c + new Vector3(0f, 0f, hz));
            }
        }

        if (spotlightTarget != null) PlaceSpotlight();
    }

    static bool TryGetDeckBounds(out Bounds bounds)
    {
        bounds = default;
        GameObject floor = GameObject.Find("Floor");
        if (floor == null) return false;
        bool found = false;
        foreach (Renderer r in floor.GetComponentsInChildren<Renderer>())
        {
            if (r.gameObject == floor) continue; // skip the big gray plane
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    void DimSun()
    {
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) l.intensity = sunIntensity;
    }

    void PlaceLantern(Vector3 groundPoint)
    {
        GameObject lantern = new GameObject("Lantern");
        lantern.transform.SetParent(transform, true);
        lantern.transform.position = groundPoint + Vector3.up * lanternHeight;

        if (lanternModel != null)
        {
            GameObject model = Instantiate(lanternModel, lantern.transform);
            foreach (Collider col in model.GetComponentsInChildren<Collider>()) Destroy(col);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            // Scale to the wanted size and center it on the light
            Bounds b = Measure(model);
            float tallest = Mathf.Max(0.0001f, Mathf.Max(b.size.x, b.size.y, b.size.z));
            model.transform.localScale = Vector3.one * (lanternSize / tallest);
            b = Measure(model);
            model.transform.position += lantern.transform.position - b.center;
        }

        Light light = lantern.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = lanternColor;
        light.intensity = lanternIntensity;
        light.range = lanternRange;
        light.shadows = LightShadows.None;

        LanternFlicker flicker = lantern.AddComponent<LanternFlicker>();
        flicker.baseIntensity = lanternIntensity;
    }

    void PlaceSpotlight()
    {
        GameObject spot = new GameObject("Serving Spotlight");
        spot.transform.SetParent(transform, true);
        spot.transform.position = spotlightTarget.position + Vector3.up * spotHeight;
        spot.transform.rotation = Quaternion.LookRotation(Vector3.down);

        Light light = spot.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = spotColor;
        light.intensity = spotIntensity;
        light.range = spotHeight * 2f;
        light.spotAngle = spotAngle;
        light.shadows = LightShadows.Soft;
    }

    static Bounds Measure(GameObject obj)
    {
        Renderer[] rs = obj.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(obj.transform.position, Vector3.one * 0.5f);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

#if UNITY_EDITOR
    void Reset()
    {
        lanternModel = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/3D_Models/LowPolyShipInteriorPack_v1.0/LowPolyShipInteriorPack_v1.0/FBX/lantern_ship.fbx");
    }
#endif

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.65f, 0.3f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * lanternHeight,
            new Vector3(deckSize.x, 0.1f, deckSize.y));
    }
}
