using System.Collections;
using UnityEngine;

public class TargetBar : MonoBehaviour
{
    public float RespawnDelay = 2f;
    public RectTransform BodyArea;

    public IEnumerator HideAndRespawn()
    {
        gameObject.SetActive(false);

        yield return new WaitForSeconds(RespawnDelay);

        float randomRotation = Random.Range(-270f, 0f);

        transform.localRotation =
            Quaternion.Euler(
                0f,
                0f,
                randomRotation
            );

        gameObject.SetActive(true);
    }
}