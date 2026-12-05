using UnityEngine;
using UnityEngine.Events;

public class FishingProgress : MonoBehaviour
{
    [Header("Settings")]
    public float ShrinkSpeed = 1f;
    public float SuccessGrow = 0.2f;
    public float FailedDecrease = 0.1f;

    public Vector3 MinScale = new Vector3(0.25f, 0.25f, 0.25f);
    public Vector3 MaxScale = new Vector3(2.6f, 2.6f, 2.6f);

    [Header("Called when limits are reached")]
    public UnityEvent OnMaxScaleReached;
    public UnityEvent OnMinScaleReached;

    public bool IsShrinking;

    private bool maxEventCalled;
    private bool minEventCalled;

    private void Update()
    {
        if (!IsShrinking)
            return;

        transform.localScale = Vector3.MoveTowards(
            transform.localScale,
            MinScale,
            ShrinkSpeed * Time.deltaTime
        );

        if (transform.localScale == MinScale)
        {
            IsShrinking = false;
            CallMinScaleEvent();
        }
    }

    public void Hooked()
    {
        GrowScale(SuccessGrow);
    }

    public void Failed_Check()
    {
        DecreaseScale(FailedDecrease);
    }

    public void GrowScale(float amount)
    {
        Vector3 newScale =
            transform.localScale + Vector3.one * amount;

        transform.localScale = Vector3.Min(newScale, MaxScale);

        minEventCalled = false;

        if (transform.localScale == MaxScale)
        {
            CallMaxScaleEvent();
        }
    }

    public void DecreaseScale(float amount)
    {
        Vector3 newScale =
            transform.localScale - Vector3.one * amount;

        transform.localScale = Vector3.Max(newScale, MinScale);

        maxEventCalled = false;

        if (transform.localScale == MinScale)
        {
            CallMinScaleEvent();
        }
    }

    public void ShrinkGradually()
    {
        if (transform.localScale != MinScale)
        {
            IsShrinking = true;
        }
    }

    private void CallMaxScaleEvent()
    {
        if (maxEventCalled)
            return;

        IsShrinking = false;
        maxEventCalled = true;
        OnMaxScaleReached?.Invoke();
    }

    private void CallMinScaleEvent()
    {
        if (minEventCalled)
            return;

        minEventCalled = true;
        OnMinScaleReached?.Invoke();
    }
}