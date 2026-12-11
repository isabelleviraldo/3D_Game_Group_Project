using UnityEngine;

// FISH AND SHIPS (Brandon) - gently rocks and bobs a customer's boat on the
// waves (added automatically by CustomerSpawner).
public class BoatRocker : MonoBehaviour
{
    public float rockDegrees = 5f;
    public float bobHeight = 0.08f;
    private Vector3 startLocalPos;
    private Quaternion startLocalRot;
    private float seed;

    void Start()
    {
        startLocalPos = transform.localPosition;
        startLocalRot = transform.localRotation;
        seed = Random.value * 10f;
    }

    void Update()
    {
        float t = Time.time + seed;
        transform.localPosition = startLocalPos + Vector3.up * Mathf.Sin(t * 1.6f) * bobHeight;
        transform.localRotation = startLocalRot *
            Quaternion.Euler(Mathf.Sin(t * 1.1f) * rockDegrees * 0.5f, 0f, Mathf.Sin(t * 1.4f) * rockDegrees);
    }
}
