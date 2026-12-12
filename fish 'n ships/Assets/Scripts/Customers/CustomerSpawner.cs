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
    public CustomerDelivery customerTemplate;

    [Header("Spots")]
    [Range(1, 5)]
    public int maxCustomers = 1;

    public float spotSpacing = 2.9f;
    public float swimDistance = 12f;

    [Header("Timing")]
    public float firstCustomerDelay = 1f;
    public float timeBetweenCustomers = 12f;
    public float respawnDelayAfterLeaving = 3f;

    [Header("Boats")]
    public GameObject boatModel;
    public float boatSize = 2.6f;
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

    private void Start()
    {
        occupied = new bool[maxCustomers];
        nextSpawnTime = Time.time + firstCustomerDelay;

        if (customerTemplate == null)
        {
            Debug.LogWarning(
                "CustomerSpawner needs a Customer Template.",
                this
            );
            return;
        }

        standHeight = customerTemplate.transform.position.y;

        source = Instantiate(customerTemplate, transform);
        source.name = "customer (spawner source)";
        source.gameObject.SetActive(false);

        if (customerTemplate.gameObject.scene.IsValid())
            customerTemplate.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (source == null || RoundManager.IsGameOver)
            return;

        if (Time.time < nextSpawnTime)
            return;

        int spot = PickFreeSpot();

        if (spot < 0)
            return;

        Spawn(spot);
        nextSpawnTime = Time.time + timeBetweenCustomers;
    }

    private int PickFreeSpot()
    {
        for (int i = 0; i < occupied.Length; i++)
        {
            if (!occupied[i])
                return i;
        }

        return -1;
    }

    private void Spawn(int spot)
    {
        Vector3 waitPosition = SpotPosition(spot);
        Vector3 startPosition =
            waitPosition + Away() * swimDistance;

        CustomerDelivery customer =
            Instantiate(
                source,
                startPosition,
                Quaternion.LookRotation(-Away())
            );

        customer.name = "Customer " + (++spawnedCount);

        CustomerMover mover =
            customer.GetComponent<CustomerMover>();

        if (mover == null)
            mover = customer.gameObject.AddComponent<CustomerMover>();

        mover.patienceSeconds = patienceSeconds;
        mover.maxTip = maxTip;
        mover.moveSpeed = swimSpeed;

        mover.Init(
            this,
            spot,
            waitPosition,
            startPosition
        );

        customer.gameObject.SetActive(true);

        if (boatModel != null)
            AddBoat(customer.transform);

        occupied[spot] = true;
    }

    public void CustomerGone(int spot)
    {
        if (occupied != null &&
            spot >= 0 &&
            spot < occupied.Length)
        {
            occupied[spot] = false;
        }

        // Wait before allowing another customer to appear.
        nextSpawnTime =
            Mathf.Max(
                nextSpawnTime,
                Time.time + respawnDelayAfterLeaving
            );
    }

    private void AddBoat(Transform customer)
    {
        GameObject holder = new GameObject("Boat");
        holder.transform.SetParent(customer, false);

        GameObject boat =
            Instantiate(boatModel, holder.transform);

        foreach (Collider collider in
                 boat.GetComponentsInChildren<Collider>(true))
        {
            Destroy(collider);
        }

        boat.transform.localPosition = Vector3.zero;
        boat.transform.localRotation = Quaternion.identity;
        boat.transform.localScale = Vector3.one;

        Bounds bounds = Measure(boat);

        float longest =
            Mathf.Max(
                0.0001f,
                Mathf.Max(bounds.size.x, bounds.size.z)
            );

        boat.transform.localScale =
            Vector3.one * (boatSize / longest);

        bounds = Measure(boat);

        Vector3 localSize =
            customer.InverseTransformVector(bounds.size);

        if (Mathf.Abs(localSize.x) > Mathf.Abs(localSize.z))
        {
            boat.transform.localRotation =
                Quaternion.Euler(0f, 90f, 0f);
        }

        bounds = Measure(boat);

        float feetY = customer.position.y - 1f;

        Collider body =
            customer.GetComponent<Collider>();

        if (body != null)
            feetY = body.bounds.min.y;

        Vector3 shift = new Vector3(
            customer.position.x - bounds.center.x,
            (feetY + feetInBoat) - bounds.max.y,
            customer.position.z - bounds.center.z
        );

        boat.transform.position += shift;

        holder.AddComponent<BoatRocker>();
    }

    private static Bounds Measure(GameObject obj)
    {
        Renderer[] renderers =
            obj.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return new Bounds(
                obj.transform.position,
                Vector3.one
            );

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);

        return bounds;
    }

    private Vector3 Away()
    {
        Vector3 direction = transform.forward;
        direction.y = 0f;

        return direction.sqrMagnitude > 0.001f
            ? direction.normalized
            : Vector3.forward;
    }

    private Vector3 SpotPosition(int index)
    {
        Vector3 right =
            Vector3.Cross(Vector3.up, Away());

        Vector3 position =
            transform.position +
            right * index * spotSpacing;

        position.y = standHeight;
        return position;
    }

#if UNITY_EDITOR
    private void Reset()
    {
        boatModel =
            UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/3D_Models/drive-download-20261201T083056Z-1-001/FBX/Boat.fbx"
            );
    }
#endif
}
