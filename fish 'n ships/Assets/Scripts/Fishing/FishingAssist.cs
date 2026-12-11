using UnityEngine;
using UnityEngine.UI;

/*
 * FISH AND SHIPS - FISHING ASSIST (Brandon)
 *
 * Makes Jason's fishing mini-game easier to understand. Put it on any object
 * in the scene (e.g. RoundManager). It:
 *   - sets friendlier difficulty numbers (slower drain, small miss penalty)
 *   - shows clear instructions on screen while fishing
 *   - shows "Caught a fish!" / "It got away!" when it ends
 *   - stops the player walking around while fishing
 */
public class FishingAssist : MonoBehaviour
{
    public static bool PlayerBusyFishing { get; private set; }

    [Header("Difficulty")]
    public bool applyDifficulty = true;
    [Tooltip("How fast the catch circle drains (Jason's default: 0.1)")]
    public float shrinkSpeed = 0.025f;
    [Tooltip("How much a hit grows it")]
    public float successGrow = 0.12f;
    [Tooltip("How much a miss shrinks it")]
    public float failedDecrease = 0.03f;
    [Tooltip("Starting size of the catch circle")]
    public float startSize = 0.25f;

    [Tooltip("Optional: drag a font here. Leave empty for the default.")]
    public Font font;

    private FishingGame game;
    private FishingProgress progress;
    private GameObject instructions;
    private Text resultText;
    private float resultUntil;

    void OnEnable() { FishingGame.OnFishingEnded += HandleEnded; }
    void OnDisable() { FishingGame.OnFishingEnded -= HandleEnded; PlayerBusyFishing = false; }

    void Start()
    {
        if (font == null) font = MenuUI.DefaultFont;
        game = FindFirstObjectByType<FishingGame>();
        progress = FindFirstObjectByType<FishingProgress>();

        if (applyDifficulty && progress != null)
        {
            progress.ShrinkSpeed = shrinkSpeed;
            progress.SuccessGrow = successGrow;
            progress.FailedDecrease = failedDecrease;
            progress.OriginalScale = Vector3.one * startSize;
            if (!progress.GameStarts) progress.transform.localScale = progress.OriginalScale;
        }

        Canvas canvas = MenuUI.CreateCanvas("Fishing Help Canvas", 60);

        // Instructions box (only while fishing)
        instructions = new GameObject("Fishing Instructions", typeof(RectTransform), typeof(Image));
        instructions.transform.SetParent(canvas.transform, false);
        RectTransform rt = instructions.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -330f);
        rt.sizeDelta = new Vector2(1000f, 120f);
        instructions.GetComponent<Image>().color = new Color(0f, 0.15f, 0.3f, 0.85f);
        MenuUI.CreateText(instructions.transform,
            "FISHING!\nHOLD SPACE to swing your bar  -  LET GO when it's on a yellow target\nHook about 3 targets to catch the fish",
            26, font, Vector2.zero, new Vector2(980f, 115f), Color.white);
        instructions.SetActive(false);

        // Result message
        resultText = MenuUI.CreateText(canvas.transform, "", 46, font,
            new Vector2(0f, 60f), new Vector2(1200f, 80f), MenuUI.TitleColor);
        resultText.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2f, -2f);
        resultText.gameObject.SetActive(false);
    }

    void Update()
    {
        bool fishing = game != null && game.IsFishing;
        PlayerBusyFishing = fishing;
        if (instructions != null) instructions.SetActive(fishing);

        if (resultText != null && resultText.gameObject.activeSelf && Time.unscaledTime > resultUntil)
            resultText.gameObject.SetActive(false);
    }

    void HandleEnded(bool caught)
    {
        if (resultText == null) return;
        resultText.text = caught ? "Caught a fish!" : "It got away... press E to try again";
        resultText.color = caught ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.6f, 0.5f);
        resultText.gameObject.SetActive(true);
        resultUntil = Time.unscaledTime + 2.5f;
    }
}
