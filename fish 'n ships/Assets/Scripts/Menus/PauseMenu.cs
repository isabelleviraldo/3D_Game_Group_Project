using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/*
 * FISH AND SHIPS - PAUSE MENU (Brandon)
 *
 * Put this on an empty GameObject in any gameplay scene.
 * Press Esc to pause/unpause. The game freezes while paused.
 *   Resume     -> back to the game
 *   Controls   -> shows the controls list
 *   Restart    -> reloads the current scene
 *   Main Menu  -> goes to the MainMenu scene
 *
 * Other scripts can check PauseMenu.IsPaused to ignore key presses while paused.
 */
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Tooltip("Name of the main menu scene")]
    public string mainMenuSceneName = "MainMenu";

    [Tooltip("Optional: drag a font here. Leave empty for the default.")]
    public Font font;

    private GameObject root;
    private GameObject mainGroup;
    private GameObject controlsGroup;

    void Start()
    {
        IsPaused = false;
        if (font == null) font = MenuUI.DefaultFont;

        MenuUI.EnsureEventSystem();
        Canvas canvas = MenuUI.CreateCanvas("Pause Menu Canvas", 100);
        root = canvas.gameObject;

        // Dark see-through overlay over the game
        MenuUI.CreatePanel(root.transform, "Dim", new Color(0f, 0f, 0f, 0.65f));

        // --- Pause screen ---
        mainGroup = MenuUI.CreatePanel(root.transform, "Paused").gameObject;
        MenuUI.CreateText(mainGroup.transform, "Paused", 100, font,
            new Vector2(0f, 300f), new Vector2(1200f, 140f), MenuUI.TitleColor);
        MenuUI.CreateButton(mainGroup.transform, "Resume", font, new Vector2(0f, 140f), Resume);
        MenuUI.CreateButton(mainGroup.transform, "Controls", font, new Vector2(0f, 30f), ShowControls);
        MenuUI.CreateButton(mainGroup.transform, "Restart", font, new Vector2(0f, -80f), Restart);
        MenuUI.CreateButton(mainGroup.transform, "Main Menu", font, new Vector2(0f, -190f), GoToMainMenu);

        // --- Controls screen ---
        controlsGroup = MenuUI.CreatePanel(root.transform, "Controls").gameObject;
        MenuUI.CreateText(controlsGroup.transform, "Controls", 90, font,
            new Vector2(0f, 300f), new Vector2(1200f, 130f), MenuUI.TitleColor);
        MenuUI.CreateText(controlsGroup.transform, MenuUI.ControlsText, 42, font,
            new Vector2(0f, 20f), new Vector2(1200f, 380f), Color.white);
        MenuUI.CreateButton(controlsGroup.transform, "Back", font, new Vector2(0f, -280f), ShowPauseScreen);

        root.SetActive(false);
    }

    void Update()
    {
        if (RoundManager.IsGameOver) return; // no pausing on the Time's Up screen

        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

        if (!IsPaused) Pause();
        else if (controlsGroup.activeSelf) ShowPauseScreen();
        else Resume();
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        root.SetActive(true);
        ShowPauseScreen();
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        root.SetActive(false);
    }

    void Restart()
    {
        IsPaused = false;
        MenuUI.LoadScene(SceneManager.GetActiveScene().path);
    }

    void GoToMainMenu()
    {
        IsPaused = false;
        MenuUI.LoadScene(mainMenuSceneName);
    }

    void ShowControls()
    {
        mainGroup.SetActive(false);
        controlsGroup.SetActive(true);
    }

    void ShowPauseScreen()
    {
        controlsGroup.SetActive(false);
        mainGroup.SetActive(true);
    }

    void OnDestroy()
    {
        // Never leave the game frozen if this scene unloads while paused
        if (IsPaused)
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }
}
