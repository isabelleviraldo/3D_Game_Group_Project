using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerBar : MonoBehaviour
{
    public FishingProgress Progress;

    [Header("Rotation")]
    public float rotationSpeed = 90f;
    public float minAngle = -270f;
    public float maxAngle = 0f;

    [Header("UI Area")]
    public RectTransform bodyArea;
    public Canvas canvas;
    public string targetTag = "Target";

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
        GameObject[] targets =
            GameObject.FindGameObjectsWithTag(targetTag);

        foreach (GameObject target in targets)
        {
            RectTransform targetRect =
                target.GetComponent<RectTransform>();

            if (targetRect == null)
                continue;

            if (IsPlayerFullyInside(bodyArea, targetRect))
            {
                Progress.Hooked();
                return;
            }
        }

        Progress.Failed_Check();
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