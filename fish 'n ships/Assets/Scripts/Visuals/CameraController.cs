using UnityEngine;

/*
 * FISH AND SHIPS - CAMERA CONTROLLER (Brandon)
 *
 * Put this on the Main Camera. Keeps the Overcooked-style angle you already
 * set, and adds camera movement:
 *   - Intro sweep: at the start the camera swoops around the ship and settles
 *   - Smooth follow: glides after the player (partly, so the deck stays in view)
 *   - Shake: a quick shake when something hits the player (e.g. a barrel)
 */
public class CameraController : MonoBehaviour
{
    static CameraController instance;

    [Header("Follow")]
    [Tooltip("Leave empty to find the object named Player")]
    public Transform target;
    [Tooltip("0 = camera never moves, 1 = fully follows the player")]
    [Range(0f, 1f)] public float followAmount = 0.5f;
    [Tooltip("Higher = snappier, lower = floatier")]
    public float smoothSpeed = 4f;

    [Header("Intro sweep")]
    public bool playIntro = true;
    public float introDuration = 3f;
    [Tooltip("How far around the ship the intro starts (degrees)")]
    public float introOrbitAngle = 140f;
    [Tooltip("How much higher/farther the intro starts")]
    public float introZoomOut = 1.8f;

    private Vector3 homePosition;   // where you placed the camera in the editor
    private Quaternion homeRotation;
    private Vector3 targetStart;    // where the player started
    private Vector3 currentFollow;  // smoothed follow offset
    private float introTimer;
    private float shakeTimer;
    private float shakeDuration;
    private float shakeStrength;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (target == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null) target = p.transform;
        }

        homePosition = transform.position;
        homeRotation = transform.rotation;
        targetStart = target != null ? target.position : Vector3.zero;
        introTimer = playIntro ? 0f : introDuration;
    }

    void LateUpdate()
    {
        // --- Smooth follow (only sideways/forward, never up/down) ---
        Vector3 wanted = Vector3.zero;
        if (target != null)
        {
            wanted = (target.position - targetStart) * followAmount;
            wanted.y = 0f;
        }
        currentFollow = Vector3.Lerp(currentFollow, wanted, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));

        Vector3 pos = homePosition + currentFollow;
        Quaternion rot = homeRotation;

        // --- Intro sweep ---
        if (introTimer < introDuration)
        {
            introTimer += Time.deltaTime;
            float t = Mathf.Clamp01(introTimer / introDuration);
            float ease = 1f - Mathf.Pow(1f - t, 3f); // fast start, gentle stop

            // Orbit around the point the camera looks at, zoomed out, then settle
            Vector3 lookPoint = LookPoint();
            float angle = Mathf.Lerp(introOrbitAngle, 0f, ease);
            float zoom = Mathf.Lerp(introZoomOut, 1f, ease);
            Quaternion orbit = Quaternion.AngleAxis(angle, Vector3.up);
            Vector3 offset = orbit * (pos - lookPoint) * zoom;
            pos = lookPoint + offset;
            rot = Quaternion.LookRotation(lookPoint - pos);
            rot = Quaternion.Slerp(rot, homeRotation, ease * ease);
        }

        // --- Shake ---
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float fade = shakeDuration > 0f ? shakeTimer / shakeDuration : 0f;
            pos += Random.insideUnitSphere * shakeStrength * fade;
        }

        transform.SetPositionAndRotation(pos, rot);
    }

    // Where the camera is pointing on the deck
    Vector3 LookPoint()
    {
        Vector3 forward = homeRotation * Vector3.forward;
        if (Mathf.Abs(forward.y) < 0.001f) return homePosition + forward * 10f;
        float distance = (targetStart.y - homePosition.y) / forward.y;
        return homePosition + forward * Mathf.Max(1f, distance) + currentFollow;
    }

    // Call from anywhere: CameraController.Shake(0.3f, 0.25f);
    public static void Shake(float strength, float duration)
    {
        if (instance == null) return;
        instance.shakeStrength = strength;
        instance.shakeDuration = duration;
        instance.shakeTimer = duration;
    }
}
