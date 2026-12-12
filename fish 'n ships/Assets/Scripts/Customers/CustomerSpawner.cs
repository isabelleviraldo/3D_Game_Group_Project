using UnityEngine;

/*
 * FISH AND SHIPS - CUSTOMER SPAWNER (Brandon)
 *
 * Sends customers to the boat. Up to "Max Customers" wait at once, each with
 * their own order. A new one swims in a few seconds after a spot frees up.
 *
 * Setup:
 *   1. Create an empty GameObject where the MIDDLE customer should wait
 *      (just outside the boat's edge). Add Component -> CustomerSpawner.
 *   2. Drag the scene's "customer" object into Customer Template.
 *   3. Use the blue arrow (Z) of the spawner to point AWAY from the boat,
 *      toward the water: customers swim in from that direction.
 *   In the Scene view you'll see yellow spheres (waiting spots) and lines
 *   (the path they swim along) when the spawner is selected.
 */
public class CustomerSpawner : MonoBehaviour
{
    [Tooltip("The scene's customer object (needs CustomerDelivery + ItemSpot). It gets hidden and copied.")]
    public CustomerDelivery customerTemplate;

    [Header("Spots")]
    [Range(1, 5)] public int maxCustomers = 3;
    [Tooltip("Gap between waiting spots")]
    public float spotSpacing = 2f;
    [Tooltip("How far out in the water customers start / leave to")]
    public float swimDistance = 12f;

    [Header("Timing")]
    public float firstCustomerDelay = 1f;
    [Tooltip("Seconds between new customers")]
    public float timeBetweenCustomers = 6f;

    [Header("Boats")]
    [Tooltip("Customers ride in on this boat (filled in automatically). Leave empty for no boat.")]
    public GameObject boatModel;
    [Tooltip("Boat length")]
    public float boatSize = 2.6f;
    [Tooltip("How far the customer's feet sink into the boat")]
    public float feetInBoat = 0.25f;

    [Header("Customer settings")]
    public float patienceSeconds = 120f;
    public int maxTip = 50;
    public float swimSpeed = 3f;

    private CustomerDelivery source;
    private bool[] occupied;
    private float nextSpawnTime;
    private float standHeight;
    private int spawnedCount;

    void Start()
    {
        occupied = new bool[maxCustomers];
        nextSpawnTime = Time.time + firstCustomerDelay;

        if (customerTemplate == null)
        {
            Debug.LogWarning("CustomerSpawner: drag the customer into Customer Template.", this);
            return;
        }

        standHeight = customerTemplate.transform.position.y;

        // Hidden copy to clone from
        source = Instantiate(customerTemplate, transform);
        source.name = "customer (spawner source)";
        source.gameObject.SetActive(false);

        if (customerTemplate.gameObject.scene.IsValid())
            customerTemplate.gameObject.SetActive(false);
    }

    void Update()
    {
        if (source == null || RoundManager.IsGameOver) return;
        if (Time.time < nextSpawnTime) return;

        int spot = PickFreeSpot();
        if (spot < 0) return;

        Spawn(spot);
        nextSpawnTime = Time.time + timeBetweenCustomers;
    }

    int PickFreeSpot()
    {
        int freeCount = 0;
        for (int i = 0; i < occupied.Length; i++) if (!occupied[i]) freeCount++;
        if (freeCount == 0) return -1;

        int pick = Random.Range(0, freeCount);
        for (int i = 0; i < occupied.Length; i++)
        {
            if (occupied[i]) continue;
            if (pick == 0) return i;
            pick--;
        }
        return -1;
    }

    void Spawn(int spot)
    {
        Vector3 waitPos = SpotPosition(spot);
        Vector3 startPos = waitPos + Away() * swimDistance;

        CustomerDelivery customer = Instantiate(source, startPos, Quaternion.LookRotation(-Away()));
        customer.name = "Customer " + (++spawnedCount);

        CustomerMover mover = customer.GetComponent<CustomerMover>();
        if (mover == null) mover = customer.gameObject.AddComponent<CustomerMover>();
        mover.patienceSeconds = patienceSeconds;
        mover.maxTip = maxTip;
        mover.moveSpeed = swimSpeed;
        mover.Init(this, spot, waitPos, startPos);

        customer.gameObject.SetActive(true); // its Start() runs before the next frame -> picks an order

        // Boat is added after activating, so its size can be measured
        if (boatModel != null) AddBoat(customer.transform);
        occupied[spot] = true;
    }

    // Puts a little boat under the customer, sized and lined up with their facing
    void AddBoat(Transform customer)
    {
        GameObject holder = new GameObject("Boat");
        holder.transform.SetParent(customer, false);

        GameObject boat = Instantiate(boatModel, holder.transform);
        foreach (Collider c in boat.GetComponentsInChildren<Collider>(true)) Destroy(c);
        boat.transform.localPosition = Vector3.zero;
        boat.transform.localRotation = Quaternion.identity;
        boat.transform.localScale = Vector3.one;

        // Size it
        Bounds b = Measure(boat);
        float longest = Mathf.Max(0.0001f, Mathf.Max(b.size.x, b.size.z));
        boat.transform.localScale = Vector3.one * (boatSize / longest);

        // Point the long side the way the customer faces (forward)
        b = Measure(boat);
        Vector3 localSize = customer.InverseTransformVector(b.size);
        if (Mathf.Abs(localSize.x) > Mathf.Abs(localSize.z))
            boat.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        // Center under the customer, top of the boat just above their feet
        b = Measure(boat);
        float feetY = customer.position.y - 1f;
        Collider body = customer.GetComponent<Collider>();
        if (body != null) feetY = body.bounds.min.y;
        Vector3 shift = new Vector3(customer.position.x - b.center.x, (feetY + feetInBoat) - b.max.y, customer.position.z - b.center.z);
        boat.transform.position += shift;

        holder.AddComponent<BoatRocker>();
    }

    static Bounds Measure(GameObject obj)
    {
        Renderer[] rs = obj.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(obj.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

#if UNITY_EDITOR
    void Reset()
    {
        boatModel = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/3D_Models/drive-download-20261201T083056Z-1-001/FBX/Boat.fbx");
    }
#endif

    public void CustomerGone(int spot)
    {
        if (occupied != null && spot >= 0 && spot < occupied.Length) occupied[spot] = false;
    }

    Vector3 Away()
    {
        Vector3 f = transform.forward; f.y = 0f;
        return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
    }

    Vector3 SpotPosition(int i)
    {
        Vector3 right = Vector3.Cross(Vector3.up, Away());
        float offset = (i - (maxCustomers - 1) / 2f) * spotSpacing;
        Vector3 p = transform.position + right * offset;
        p.y = customerTemplate != null ? (Application.isPlaying ? standHeight : customerTemplate.transform.position.y) : transform.position.y;
        return p;
    }

    // Shows the spots and swim paths in the Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i < maxCustomers; i++)
        {
            Vector3 p = SpotPosition(i);
            Gizmos.DrawWireSphere(p, 0.5f);
            Gizmos.DrawLine(p, p + Away() * swimDistance);
        }
    }
}
