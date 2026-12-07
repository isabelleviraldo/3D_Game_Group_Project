using UnityEngine;

// FISH AND SHIPS (Brandon) - makes a lantern light flicker like a flame and
// sway gently like it's hanging on a rocking ship. Added by ShipLanterns.
public class LanternFlicker : MonoBehaviour
{
    public float baseIntensity = 3f;
    public float flickerAmount = 0.25f;
    public float swayDegrees = 6f;

    private Light lanternLight;
    private float seed;
    private Quaternion startRotation;

    void Start()
    {
        lanternLight = GetComponent<Light>();
        seed = Random.value * 100f;
        startRotation = transform.rotation;
    }

    void Update()
    {
        float t = Time.time + seed;
        if (lanternLight != null)
        {
            float noise = Mathf.PerlinNoise(t * 3f, seed) - 0.5f;
            lanternLight.intensity = baseIntensity * (1f + noise * 2f * flickerAmount);
        }
        transform.rotation = startRotation * Quaternion.Euler(Mathf.Sin(t * 0.9f) * swayDegrees, 0f, Mathf.Sin(t * 0.7f) * swayDegrees * 0.6f);
    }
}
