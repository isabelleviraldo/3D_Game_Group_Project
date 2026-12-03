using UnityEngine;

/*
 * FISH AND SHIPS - MAIN MENU (Brandon)
 *
 * Put this on an empty GameObject in the MainMenu scene. It builds the whole
 * title screen when the game starts:
 *   Play      -> loads the game scene (set Game Scene Name below)
 *   Controls  -> shows the controls list
 *   Quit      -> closes the game (stops Play mode in the editor)
 */
public class MainMenu : MonoBehaviour
{
    [Tooltip("Name of the scene the Play button opens")]
    public string gameSceneName = "cooking-game-loop";

    public string gameTitle = "Fish and Ships";
    public string subtitle = "A seafaring cooking game";

    [Tooltip("Optional: drag a font here (e.g. from kenney_ui-pack/Font). Leave empty for the default.")]
    public Font font;

    private GameObject mainGroup;
    private GameObject controlsGroup;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (font == null) font = MenuUI.DefaultFont;

        MenuUI.EnsureEventSystem();
        Canvas canvas = MenuUI.CreateCanvas("Main Menu Canvas", 10);
        MenuUI.CreatePanel(canvas.transform, "Background", MenuUI.OceanBlue);

        // --- Main screen ---
        mainGroup = MenuUI.CreatePanel(canvas.transform, "Main").gameObject;
        MenuUI.CreateText(mainGroup.transform, gameTitle, 120, font,
            new Vector2(0f, 290f), new Vector2(1400f, 160f), MenuUI.TitleColor);
        MenuUI.CreateText(mainGroup.transform, subtitle, 40, font,
            new Vector2(0f, 190f), new Vector2(1400f, 60f), Color.white);

        MenuUI.CreateButton(mainGroup.transform, "Play", font, new Vector2(0f, 40f), PlayGame);
        MenuUI.CreateButton(mainGroup.transform, "Controls", font, new Vector2(0f, -80f), ShowControls);
        MenuUI.CreateButton(mainGroup.transform, "Quit", font, new Vector2(0f, -200f), MenuUI.QuitGame);

        // --- Controls screen ---
        controlsGroup = MenuUI.CreatePanel(canvas.transform, "Controls").gameObject;
        MenuUI.CreateText(controlsGroup.transform, "Controls", 90, font,
            new Vector2(0f, 300f), new Vector2(1400f, 130f), MenuUI.TitleColor);
        MenuUI.CreateText(controlsGroup.transform, MenuUI.ControlsText, 42, font,
            new Vector2(0f, 20f), new Vector2(1200f, 380f), Color.white);
        MenuUI.CreateButton(controlsGroup.transform, "Back", font, new Vector2(0f, -280f), ShowMain);

        ShowMain();
    }

    void PlayGame() => MenuUI.LoadScene(gameSceneName);

    void ShowControls()
    {
        mainGroup.SetActive(false);
        controlsGroup.SetActive(true);
    }

    void ShowMain()
    {
        controlsGroup.SetActive(false);
        mainGroup.SetActive(true);
    }
}
