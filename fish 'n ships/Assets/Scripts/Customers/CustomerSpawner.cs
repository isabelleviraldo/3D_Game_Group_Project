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

        customer.gameObject.SetActive(true); // Start() runs now -> picks an order
        occupied[spot] = true;
    }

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
