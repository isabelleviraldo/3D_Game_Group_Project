using UnityEngine;

public class TargetBar : MonoBehaviour
{
    public RectTransform BodyArea;

    private void Awake()
    {
        if (BodyArea == null)
        {
            BodyArea = GetComponent<RectTransform>();
        }
    }
}