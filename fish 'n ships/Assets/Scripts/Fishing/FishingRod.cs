using UnityEngine;
using UnityEngine.InputSystem;

public class FishingRod : MonoBehaviour
{
    public FishingGame fishingGame;
    public GameObject fishingRod;
    public string playerTag = "Player";
    private bool playerInsideArea;
    private bool started;
    private void Update()
    {
        if (!playerInsideArea)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (!fishingGame.IsFishing)
            {
                fishingGame.StartGame();
                started = true;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInsideArea = true;
            Debug.Log("Player entered fishing area.");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInsideArea = false;
            Debug.Log("Player left fishing area.");
        }
    }
}