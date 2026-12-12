using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerBar : MonoBehaviour
{
    [Header("Settings")]
    public FishingProgress Progress;

    public float rotationSpeed = 90f;
    public float minAngle = -270f;
    public float maxAngle = 0f;

    public RectTransform bodyArea;
    public Canvas canvas;
    public string targetTag = "Target";

    [Tooltip("(Brandon) Count a hit when the CENTER of your bar is on a target, instead of the whole bar being inside it")]
    public bool forgivingHits = true;

    [Tooltip("(Brandon) Hold SPACE to swing, let go on a target to hook it. Off = Jason's original mouse controls")]
    public bool useSpaceControls = true;

    private float currentAngle;
    private float startingZRotation;

    private void Start()
    {
        startingZRotation = transform.localEulerAngles.z;
        currentAngle = 0f;

        if (bodyArea == null)
        {
            bodyArea = GetComponent<RectTransform>();
        }
    }

    private void Update()
    {
        if (!Progress.GameStarts || Progress == null)
        {
            return;
        }

        if (useSpaceControls)
        {
            // (Brandon) One-button controls: HOLD Space to swing the bar,
            // LET GO on a yellow target to hook it. The bar then swings back.
            Keyboard kb = Keyboard.current;
            bool holding = kb != null && kb.spaceKey.isPressed;

            if (kb != null && kb.spaceKey.wasReleasedThisFrame)
                CheckBodyArea();

            if (holding)
                currentAngle -= rotationSpeed * Time.deltaTime;
            else
                currentAngle += rotationSpeed * 2f * Time.deltaTime; // return a bit faster
        }
        else
        {
            if (Mouse.current != null &&
                Mouse.current.rightButton.wasPressedThisFrame)
            {
                CheckBodyArea();
            }

            if (Mouse.current != null &&
                Mouse.current.leftButton.isPressed)
            {
                currentAngle -= rotationSpeed * Time.deltaTime;
            }
            else
            {
                currentAngle += rotationSpeed * Time.deltaTime;
            }
        }

        currentAngle = Mathf.Clamp(
            currentAngle,
            minAngle,
            maxAngle
        );

        transform.localRotation = Quaternion.Euler(
            0f,
            0f,
            startingZRotation + currentAngle
        );
    }

    private void CheckBodyArea()
    {
        GameObject[] targets = GameObject.FindGameObjectsWithTag(targetTag);

        foreach (GameObject target in targets)
        {
            TargetBar targetBar = target.GetComponent<TargetBar>();

            if (targetBar == null)
            {
                targetBar = target.GetComponentInParent<TargetBar>();
            }

            if (targetBar == null)
            {
                targetBar = target.GetComponentInChildren<TargetBar>();
            }

            if (targetBar == null)
                continue;

            RectTransform targetRect = targetBar.BodyArea;

            if (targetRect == null)
                continue;

            bool hit = forgivingHits
                ? IsCenterInside(bodyArea, targetRect)
                : IsPlayerFullyInside(bodyArea, targetRect);
            if (hit)
            {
                Debug.Log("Target successfully detected.");
                Progress.Hooked();
                StartCoroutine(targetBar.HideAndRespawn());

                return;
            }
        }

        Debug.Log("No target detected.");
        Progress.Failed_Check();
    }

    // (Brandon) Friendlier check: is the middle of the player's bar over the target?
    private bool IsCenterInside(RectTransform player, RectTransform target)
    {
        Vector3[] corners = new Vector3[4];
        player.GetWorldCorners(corners);
        Vector3 center = (corners[0] + corners[2]) * 0.5f;
        Camera uiCamera = GetUICamera();
        Vector2 screenCenter = RectTransformUtility.WorldToScreenPoint(uiCamera, center);
        return RectTransformUtility.RectangleContainsScreenPoint(target, screenCenter, uiCamera);
    }

    private bool IsPlayerFullyInside(
        RectTransform player,
        RectTransform target)
    {
        Vector2[] playerCorners =
            GetScreenCorners(player);

        Camera uiCamera = GetUICamera();

        foreach (Vector2 corner in playerCorners)
        {
            bool cornerInsideTarget =
                RectTransformUtility.RectangleContainsScreenPoint(
                    target,
                    corner,
                    uiCamera
                );

            if (!cornerInsideTarget)
            {
                return false;
            }
        }

        return true;
    }

    private Vector2[] GetScreenCorners(
        RectTransform rectTransform)
    {
        Vector3[] worldCorners = new Vector3[4];
        rectTransform.GetWorldCorners(worldCorners);

        Vector2[] screenCorners = new Vector2[4];
        Camera uiCamera = GetUICamera();

        for (int i = 0; i < worldCorners.Length; i++)
        {
            screenCorners[i] =
                RectTransformUtility.WorldToScreenPoint(
                    uiCamera,
                    worldCorners[i]
                );
        }

        return screenCorners;
    }

    private Camera GetUICamera()
    {
        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            return canvas.worldCamera;
        }

        return null;
    }
}