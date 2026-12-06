using UnityEngine;

public class FishingGame : MonoBehaviour
{
    [Header("Settings")]
    public bool IsFishing = false;
    public FishingProgress progress;
    public GameObject game;

    public void Start()
    {
        StartGame();
    }

    public void StartGame()
    {
        if (!IsFishing)
        {
            progress.StartGame();
            IsFishing = true;
        }
    }

    public void FishingSuccess()
    {
        Debug.Log("FishingSuccess");
    }

    public void FishingFail()
    {
        Debug.Log("FishingFail");
    }
}
