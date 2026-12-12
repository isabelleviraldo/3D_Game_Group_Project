using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/*
 * FISH AND SHIPS - ROUND MANAGER (Brandon)
 *
 * Timer + score + game over, Overcooked style.
 * Put this on an empty GameObject in the gameplay scene.
 *
 *   - Shows SCORE (top left) and TIME LEFT (top right)
 *   - Every delivered order adds points (CustomerDelivery calls OrderDelivered)
 *   - When the timer hits 0, the game freezes and a "Time's Up!" screen shows
 *     the final score with Play Again / Main Menu buttons
 *
 * Other scripts can check RoundManager.IsGameOver.
 */
public class RoundManager : MonoBehaviour
{
    public static RoundManager Instance { get; private set; }
    public static bool IsGameOver { get; private set; }

    [Header("Round")]
    [Tooltip("Length of one round in seconds (180 = 3 minutes)")]
    public float roundLengthSeconds = 180f;
    [Tooltip("Points for each delivered order")]
    public int pointsPerOrder = 100;

    [Header("Star rating (shown on the Time's Up screen)")]
    public int oneStarScore = 200;
    public int twoStarScore = 400;
    public int threeStarScore = 600;

    [Header("Menus")]
    public string mainMenuSceneName = "MainMenu";
    [Tooltip("Optional: drag a font here. Leave empty for the default.")]
    public Font font;

    public int Score { get; private set; }
    public int OrdersDelivered { get; private set; }
    public int TipsEarned { get; private set; }
    public float TimeLeft { get; private set; }

    private Text scoreText;
    private Text timerText;
    private GameObject gameOverRoot;
    private Text resultsText;
    private Text starsText;

    void Awake()
    {
        Instance = this;
        IsGameOver = false;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (font == null) font = MenuUI.DefaultFont;
        TimeLeft = roundLengthSeconds;
        MenuUI.EnsureEventSystem();

        // --- HUD (always on screen) ---
        Canvas hud = MenuUI.CreateCanvas("Round HUD Canvas", 50);
        // Top right (top left is used by the cooking mini-game status box)
        scoreText = MenuUI.CreateText(hud.transform, "", 44, font,
            new Vector2(740f, 490f), new Vector2(420f, 70f), Color.white);
        timerText = MenuUI.CreateText(hud.transform, "", 44, font,
            new Vector2(740f, 430f), new Vector2(420f, 70f), Color.white);
        scoreText.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2f, -2f);
        timerText.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2f, -2f);

        // --- Game over screen (hidden until time runs out) ---
        Canvas over = MenuUI.CreateCanvas("Game Over Canvas", 200);
        gameOverRoot = over.gameObject;
        MenuUI.CreatePanel(gameOverRoot.transform, "Dim", new Color(0f, 0f, 0f, 0.75f));
        MenuUI.CreateText(gameOverRoot.transform, "Time's Up!", 110, font,
            new Vector2(0f, 340f), new Vector2(1400f, 140f), MenuUI.TitleColor);
        starsText = MenuUI.CreateText(gameOverRoot.transform, "", 100, font,
            new Vector2(0f, 220f), new Vector2(1400f, 120f), Color.white);
        starsText.supportRichText = true;
        resultsText = MenuUI.CreateText(gameOverRoot.transform, "", 42, font,
            new Vector2(0f, 85f), new Vector2(1400f, 170f), Color.white);
        MenuUI.CreateButton(gameOverRoot.transform, "Play Again", font, new Vector2(0f, -60f), PlayAgain);
        MenuUI.CreateButton(gameOverRoot.transform, "Main Menu", font, new Vector2(0f, -180f), GoToMainMenu);
        gameOverRoot.SetActive(false);

        RefreshHud();
    }

    void Update()
    {
        if (IsGameOver) return;

        // Time.deltaTime is 0 while the pause menu is open, so the timer pauses too
        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            EndRound();
        }
        RefreshHud();
    }

    // Called by CustomerDelivery when the right dish is delivered
    public static void OrderDelivered(string dishName, int tip = 0)
    {
        if (Instance == null || IsGameOver) return;
        int points = Instance.pointsPerOrder + Mathf.Max(0, tip);
        Instance.Score += points;
        Instance.OrdersDelivered++;
        Instance.TipsEarned += Mathf.Max(0, tip);
        Debug.Log("Delivered " + dishName + " (+" + Instance.pointsPerOrder + " +" + tip + " tip). Score: " + Instance.Score);
        Instance.RefreshHud();
    }

    void RefreshHud()
    {
        if (scoreText == null) return;
        scoreText.text = "Score: " + Score;

        int seconds = Mathf.CeilToInt(TimeLeft);
        timerText.text = "Time: " + (seconds / 60) + ":" + (seconds % 60).ToString("00");
        timerText.color = TimeLeft <= 30f ? new Color(1f, 0.35f, 0.3f) : Color.white;
    }

    void EndRound()
    {
        IsGameOver = true;
        Time.timeScale = 0f;
        int stars = StarsEarned;
        string gold = "<color=#FFD23F>\u2605</color>", grey = "<color=#555555>\u2605</color>";
        starsText.text = (stars >= 1 ? gold : grey) + " " + (stars >= 2 ? gold : grey) + " " + (stars >= 3 ? gold : grey);
        string[] verdicts = { "Sunk! Try again", "Smooth sailing!", "Ship shape!", "Captain of the Seas!" };
        string next = stars == 0 ? "Score " + oneStarScore + " for 1 star"
                    : stars == 1 ? "Score " + twoStarScore + " for 2 stars"
                    : stars == 2 ? "Score " + threeStarScore + " for 3 stars" : "Perfect round!";
        resultsText.text = verdicts[stars] + "   (" + next + ")\n" +
                           "Orders delivered: " + OrdersDelivered + "   Tips: " + TipsEarned + "   Final score: " + Score;
        gameOverRoot.SetActive(true);
        Debug.Log("Round over. Score: " + Score);
    }

    public int StarsEarned =>
        Score >= threeStarScore ? 3 : Score >= twoStarScore ? 2 : Score >= oneStarScore ? 1 : 0;

    void PlayAgain()
    {
        IsGameOver = false;
        MenuUI.LoadScene(SceneManager.GetActiveScene().path);
    }

    void GoToMainMenu()
    {
        IsGameOver = false;
        MenuUI.LoadScene(mainMenuSceneName);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (IsGameOver)
        {
            IsGameOver = false;
            Time.timeScale = 1f;
        }
    }
}
