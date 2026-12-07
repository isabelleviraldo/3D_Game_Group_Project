using UnityEngine;

/*
 * FISH AND SHIPS - BARREL SPAWNER (Brandon)
 *
 * Moving obstacle: every so often the ship "rocks" and a barrel rolls across
 * the deck. Getting hit knocks you back and makes you drop what you're holding.
 *
 * Setup:
 *   1. Create an empty GameObject at the EDGE of the deck where barrels start.
 *   2. Add Component -> BarrelSpawner (the barrel model fills in automatically).
 *   3. Rotate it so the blue arrow (Z) points ACROSS the deck.
 *   With it selected, the Scene view shows a red box: the area barrels roll through.
 */
public class BarrelSpawner : MonoBehaviour
{
    [Tooltip("Barrel model (filled in automatically). Leave empty to use a plain cylinder.")]
    public GameObject barrelModel;

    [Header("Path")]
    [Tooltip("How far barrels roll before disappearing")]
    public float rollDistance = 16f;
    [Tooltip("Barrels pick a random lane across this width")]
    public float laneWidth = 8f;

    [Header("Timing")]
    public float firstBarrelDelay = 10f;
    public float minTimeBetween = 8f;
    public float maxTimeBetween = 14f;
    [Tooltip("Seconds of warning (wobble + red line) before it rolls")]
    public float warningTime = 1.5f;

    [Header("Barrel")]
    public float rollSpeed = 6f;
    [Tooltip("Barrel length (its size)")]
    public float barrelSize = 1.1f;
    public float knockbackForce = 12f;

    private float nextBarrelTime;

    void Start()
    {
        nextBarrelTime = Time.time + firstBarrelDelay;
    }

    void Update()
    {
        if (RoundManager.IsGameOver || PauseMenu.IsPaused) return;
        if (Time.time < nextBarrelTime) return;

        SpawnBarrel();
        nextBarrelTime = Time.time + Random.Range(minTimeBetween, maxTimeBetween);
    }

    Vector3 Forward()
    {
        Vector3 f = transform.forward; f.y = 0f;
        return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
    }

    public void SpawnBarrel()
    {
        Vector3 forward = Forward();
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        float radius = barrelSize * 0.45f;

        Vector3 start = transform.position + side * Random.Range(-laneWidth / 2f, laneWidth / 2f);
        start.y = transform.position.y + radius;

        // Root: moves along the path
        GameObject root = new GameObject("Rolling Barrel");
        root.transform.position = start;
        root.transform.rotation = Quaternion.LookRotation(forward);

        // Spinner: rotates to look like rolling
        GameObject spinner = new GameObject("Spinner");
        spinner.transform.SetParent(root.transform, false);

        BuildVisual(spinner.transform);

        RollingBarrel barrel = root.AddComponent<RollingBarrel>();
        barrel.speed = rollSpeed;
        barrel.distance = rollDistance;
        barrel.warningTime = warningTime;
        barrel.radius = radius;
        barrel.knockbackForce = knockbackForce;
        barrel.Setup(spinner.transform);
    }

    // Puts the barrel model on its side, centered on the spinner, at the right size
    void BuildVisual(Transform spinner)
    {
        GameObject model;
        if (barrelModel != null)
        {
            model = Instantiate(barrelModel);
        }
        else
        {
            model = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            model.GetComponent<Renderer>().material.color = new Color(0.55f, 0.33f, 0.15f);
        }
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Destroy(c);

        // Measure standing up, scale to the wanted size
        model.transform.position = Vector3.zero;
        model.transform.rotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        Bounds b = MeasureBounds(model);
        float tallest = Mathf.Max(0.0001f, Mathf.Max(b.size.x, b.size.y, b.size.z));
        model.transform.localScale = Vector3.one * (barrelSize / tallest);

        // Lay it on its side (long axis sideways, so it rolls forward)
        model.transform.SetParent(spinner, false);
        model.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        model.transform.localPosition = Vector3.zero;

        // Center it on the spinner so it spins around its middle
        Bounds placed = MeasureBounds(model);
        model.transform.position += spinner.position - placed.center;
    }

    static Bounds MeasureBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(obj.transform.position, Vector3.one);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

#if UNITY_EDITOR
    void Reset()
    {
        barrelModel = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/3D_Models/LowPolyShipInteriorPack_v1.0/LowPolyShipInteriorPack_v1.0/FBX/barrel.fbx");
    }
#endif

    void OnDrawGizmosSelected()
    {
        Vector3 forward = Forward();
        Gizmos.color = new Color(1f, 0.2f, 0.1f, 0.8f);
        Gizmos.matrix = Matrix4x4.TRS(
            transform.position + forward * rollDistance / 2f,
            Quaternion.LookRotation(forward), Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(laneWidth, 0.2f, rollDistance));
    }
}
