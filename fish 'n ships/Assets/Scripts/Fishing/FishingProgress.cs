using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class FishingProgress : MonoBehaviour
{
    [Header("Settings")]
    public float ShrinkSpeed = 1f;
    public float SuccessGrow = 0.2f;
    public float FailedDecrease = 0.1f;

    public Vector3 MinScale = new Vector3(0.025f, 0.025f, 0.025f);
    public Vector3 MaxScale = new Vector3(0.6f, 0.6f, 0.6f);
    public Vector3 OriginalScale = new Vector3(0.15f, 0.15f, 0.15f);

    public bool GameStarts = false;
    public bool Success = false;

    public FishingGame GameManager;
    private Coroutine progressCoroutine;

    public void StartGame()
    {
        if (progressCoroutine != null)
        {
            StopCoroutine(progressCoroutine);
        }

        GameStarts = true;
        Success = false;

        progressCoroutine = StartCoroutine(ShrinkLoop());
    }

    public void reset()
    {
        GameStarts = false;
        Success = false;
        transform.localScale = OriginalScale;
    }

    private IEnumerator ShrinkLoop()
    {
        while (GameStarts)
        {
            transform.localScale = Vector3.MoveTowards(
                transform.localScale,
                MinScale,
                ShrinkSpeed * Time.deltaTime
            );

            if (IsAtScale(MinScale))
            {
                transform.localScale = MinScale;
                EndGame(false);
                yield break;
            }

            yield return null;
        }
    }

    public void Hooked()
    {
        if (!GameStarts)
            return;

        GrowScale(SuccessGrow);
    }

    public void Failed_Check()
    {
        if (!GameStarts)
            return;

        DecreaseScale(FailedDecrease);
    }

    public void GrowScale(float amount)
    {
        Vector3 newScale = transform.localScale + Vector3.one * amount;

        transform.localScale = Vector3.Min(newScale, MaxScale);

        if (IsAtScale(MaxScale))
        {
            transform.localScale = MaxScale;
            EndGame(true);
        }
    }

    public void DecreaseScale(float amount)
    {
        Vector3 newScale = transform.localScale - Vector3.one * amount;

        transform.localScale = Vector3.Max(newScale, MinScale);

        if (IsAtScale(MinScale))
        {
            transform.localScale = MinScale;
            EndGame(false);
        }
    }

    private void EndGame(bool didSucceed)
    {
        GameStarts = false;
        Success = didSucceed;

        if (progressCoroutine != null)
        {
            StopCoroutine(progressCoroutine);
            progressCoroutine = null;
        }

        if (Success)
        {
            GameManager.FishingSuccess();
        }
        else
        {
            GameManager.FishingFail();
        }
    }

    private bool IsAtScale(Vector3 targetScale)
    {
        return Vector3.Distance(
            transform.localScale,
            targetScale
        ) < 0.001f;
    }
}