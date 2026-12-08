using UnityEngine;

public class FishingGame : MonoBehaviour
{
    [Header("Settings")]
    public bool IsFishing = false;
    public FishingProgress progress;
    public GameObject fish;
    public Transform fishingSpot;
    public Vector3 spawnOffset = new Vector3(2f, 0f, 0f);
    [Header("Minigame UI")]
    public CanvasGroup MinigameGroup;

    public void Start()
    {
        SetMinigameVisible(false);
    }

    private void SetMinigameVisible(bool visible)
    {
        if (MinigameGroup == null)
            return;

        MinigameGroup.alpha = visible ? 1f : 0f;
        MinigameGroup.interactable = visible;
        MinigameGroup.blocksRaycasts = visible;
    }
    
    public void StartGame()
    {
        if (!IsFishing)
        {
            progress.StartGame();
            IsFishing = true;
            SetMinigameVisible(true);
        }
    }

    public void FishingSuccess()
    {
        Debug.Log("FishingSuccess");
        SpawnFish();
        IsFishing = false;
        SetMinigameVisible(false);
        progress.reset();
    }

    public void FishingFail()
    {
        Debug.Log("FishingFail");
        IsFishing = false;
        SetMinigameVisible(false);
        progress.reset();
    }

    public void SpawnFish()
    {
        Vector3 spawnPosition = fishingSpot.position + spawnOffset;

        Instantiate(fish, spawnPosition, fishingSpot.rotation);
    }
}
