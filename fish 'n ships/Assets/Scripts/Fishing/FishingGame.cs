using UnityEngine;

public class FishingGame : MonoBehaviour
{
    // (Brandon) Other scripts can listen for the result: true = caught, false = got away
    public static System.Action<bool> OnFishingEnded;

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
        OnFishingEnded?.Invoke(true);
        SpawnFish();
        IsFishing = false;
        SetMinigameVisible(false);
        progress.reset();
    }

    public void FishingFail()
    {
        Debug.Log("FishingFail");
        OnFishingEnded?.Invoke(false);
        IsFishing = false;
        SetMinigameVisible(false);
        progress.reset();
    }

    public void SpawnFish()
    {
        Vector3 spawnPosition = fishingSpot.position + spawnOffset;

        GameObject caught = Instantiate(fish, spawnPosition, fishingSpot.rotation);

        // (Brandon) Hand the fish straight to the player if their hands are free
        PickupItem item = caught.GetComponent<PickupItem>();
        PlayerCarry carry = FindFirstObjectByType<PlayerCarry>();
        if (item != null && carry != null && !carry.IsHoldingItem)
            carry.GiveItem(item);
    }
}
