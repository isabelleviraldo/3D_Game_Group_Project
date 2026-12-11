using UnityEngine;

/*
 * FISH AND SHIPS - CUSTOMER MOVER (Brandon)
 *
 * Moves one customer: swims in to a waiting spot, waits (with patience),
 * then swims away. Added automatically by CustomerSpawner.
 *
 *   Arriving -> Waiting -> Leaving -> (removed)
 *
 * While waiting, patience counts down. Serve them fast for a bigger tip.
 * If patience runs out they leave angry (no points).
 */
public class CustomerMover : MonoBehaviour
{
    public enum State { Arriving, Waiting, Leaving }

    [Tooltip("Swimming speed")]
    public float moveSpeed = 3f;
    [Tooltip("How long they wait for their food (seconds)")]
    public float patienceSeconds = 120f;
    [Tooltip("Biggest tip for serving instantly")]
    public int maxTip = 50;
    [Tooltip("How much they bob up and down while swimming")]
    public float bobHeight = 0.15f;

    public State CurrentState { get; private set; } = State.Arriving;
    public bool IsWaiting => CurrentState == State.Waiting;
    public bool LeftAngry { get; private set; }
    public float PatienceLeft { get; private set; }
    public float PatienceFraction => patienceSeconds > 0f ? Mathf.Clamp01(PatienceLeft / patienceSeconds) : 0f;

    private CustomerSpawner spawner;
    private int spotIndex;
    private Vector3 waitPosition;
    private Vector3 exitPosition;
    private Vector3 lookAtBoat;
    private float bobTimer;

    public void Init(CustomerSpawner owner, int spot, Vector3 waitPos, Vector3 exitPos)
    {
        spawner = owner;
        spotIndex = spot;
        waitPosition = waitPos;
        exitPosition = exitPos;
        lookAtBoat = waitPos - exitPos; // face toward the boat once they arrive
        lookAtBoat.y = 0f;
        PatienceLeft = patienceSeconds;
        CurrentState = State.Arriving;
    }

    void Update()
    {
        switch (CurrentState)
        {
            case State.Arriving:
                if (SwimTo(waitPosition))
                {
                    CurrentState = State.Waiting;
                    if (lookAtBoat.sqrMagnitude > 0.001f)
                        transform.rotation = Quaternion.LookRotation(lookAtBoat);
                }
                break;

            case State.Waiting:
                PatienceLeft -= Time.deltaTime;
                if (PatienceLeft <= 0f)
                {
                    PatienceLeft = 0f;
                    LeftAngry = true;
                    Debug.Log(name + " got tired of waiting and left!");
                    Leave();
                }
                break;

            case State.Leaving:
                if (SwimTo(exitPosition))
                {
                    if (spawner != null) spawner.CustomerGone(spotIndex);
                    Destroy(gameObject);
                }
                break;
        }
    }

    // Moves toward a point with a little swimming bob. Returns true when arrived.
    bool SwimTo(Vector3 target)
    {
        Vector3 flatPos = transform.position; flatPos.y = target.y;
        Vector3 next = Vector3.MoveTowards(flatPos, target, moveSpeed * Time.deltaTime);

        Vector3 dir = next - flatPos; dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);

        bobTimer += Time.deltaTime;
        bool arrived = Vector3.Distance(next, target) < 0.02f;
        bool hasBoat = transform.Find("Boat") != null; // the boat rocks instead
        next.y = target.y + (arrived || hasBoat ? 0f : Mathf.Sin(bobTimer * 6f) * bobHeight);
        transform.position = next;
        return arrived;
    }

    // Tip based on how much patience is left when served
    public int TipForServingNow() => Mathf.RoundToInt(maxTip * PatienceFraction);

    // Swim away. Any dish on their spot leaves with them.
    public void Leave()
    {
        if (CurrentState == State.Leaving) return;
        CurrentState = State.Leaving;

        ItemSpot spot = GetComponent<ItemSpot>();
        if (spot != null)
        {
            PickupItem dish;
            while ((dish = spot.TakeItem()) != null)
            {
                Collider c = dish.GetComponent<Collider>();
                if (c != null) c.enabled = false;
                dish.transform.SetParent(transform, true); // carry it away
            }
        }
    }
}
