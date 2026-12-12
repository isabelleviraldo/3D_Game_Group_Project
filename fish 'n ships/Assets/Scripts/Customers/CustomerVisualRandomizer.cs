using UnityEngine;

public class CustomerVisualRandomizer : MonoBehaviour
{
    public GameObject[] characterPrefabs;

    [Header("Character placement in boat")]
    public Vector3 visualLocalPosition = new Vector3(0f, -0.65f, 0f);
    public Vector3 visualLocalEulerAngles = Vector3.zero;
    public Vector3 visualLocalScale = Vector3.one;

    private void OnEnable()
    {
        if (!Application.isPlaying)
            return;

        CreateRandomVisual();
    }

    private void CreateRandomVisual()
    {
        foreach (Transform child in transform)
        {
            if (child.name == "Customer Character Visual")
                Destroy(child.gameObject);
        }

        if (characterPrefabs == null || characterPrefabs.Length == 0)
        {
            Debug.LogWarning("No customer character prefabs assigned.", this);
            return;
        }

        GameObject prefab =
            characterPrefabs[Random.Range(0, characterPrefabs.Length)];

        if (prefab == null)
            return;

        GameObject visual = Instantiate(prefab, transform);
        visual.name = "Customer Character Visual";

        visual.transform.localPosition = visualLocalPosition;
        visual.transform.localRotation =
            Quaternion.Euler(visualLocalEulerAngles);
        visual.transform.localScale = visualLocalScale;

        foreach (Collider collider in
                 visual.GetComponentsInChildren<Collider>(true))
        {
            Destroy(collider);
        }
    }
}