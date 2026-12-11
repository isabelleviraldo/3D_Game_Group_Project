using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/*
 * FISH AND SHIPS - MENU HELPERS (Brandon)
 *
 * Shared helper code used by MainMenu and PauseMenu. It builds the menu
 * screens with code (canvas, panels, text, buttons) so nobody has to
 * hand-build UI in their scenes, and it handles loading scenes.
 */
public static class MenuUI
{
    public const string ControlsText =
        "WASD / Arrow Keys  -  Move\n" +
        "Space  -  Dash\n" +
        "F  -  Pick up / Put down\n" +
        "E  -  Interact (fish, cook)\n" +
        "Esc  -  Pause";

    public static readonly Color OceanBlue = new Color(0.05f, 0.25f, 0.45f, 1f);
    public static readonly Color ButtonColor = new Color(0.95f, 0.55f, 0.15f, 1f);
    public static readonly Color TitleColor = new Color(1f, 0.85f, 0.35f, 1f);

    public static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    // ---------- Building UI ----------

    public static Canvas CreateCanvas(string name, int sortOrder)
    {
        GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    // Buttons need an EventSystem to receive mouse clicks
    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // An empty full-screen container (optionally with a background color)
    public static RectTransform CreatePanel(Transform parent, string name, Color? color = null)
    {
        GameObject go = color.HasValue
            ? new GameObject(name, typeof(RectTransform), typeof(Image))
            : new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        if (color.HasValue) go.GetComponent<Image>().color = color.Value;
        return rt;
    }

    public static Text CreateText(Transform parent, string content, int fontSize, Font font,
        Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;

        Text text = go.GetComponent<Text>();
        text.text = content;
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    public static Button CreateButton(Transform parent, string label, Font font, Vector2 position, UnityAction onClick)
    {
        GameObject go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(420f, 90f);

        Image image = go.GetComponent<Image>();
        image.color = Color.white;

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = Color.Lerp(ButtonColor, Color.white, 0.35f);
        colors.selectedColor = Color.Lerp(ButtonColor, Color.white, 0.35f);
        colors.pressedColor = Color.Lerp(ButtonColor, Color.black, 0.25f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(() => SoundManager.Play("ui_click"));
        button.onClick.AddListener(onClick);

        CreateText(go.transform, label, 40, font, Vector2.zero, rt.sizeDelta, Color.white);
        return button;
    }

    // ---------- Scenes ----------

    // Accepts a scene name ("MainMenu") or a scene path ("Assets/Scenes/MainMenu.unity")
    public static void LoadScene(string sceneNameOrPath)
    {
        Time.timeScale = 1f;

        // Works in builds and in the editor when the scene is in Build Profiles / Build Settings
        if (Application.CanStreamedLevelBeLoaded(sceneNameOrPath))
        {
            SceneManager.LoadScene(sceneNameOrPath);
            return;
        }

#if UNITY_EDITOR
        // In the editor, also allow scenes that aren't in the build list yet
        string path = sceneNameOrPath;
        if (!path.EndsWith(".unity"))
        {
            path = null;
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets(sceneNameOrPath + " t:Scene"))
            {
                string candidate = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(candidate) == sceneNameOrPath)
                {
                    path = candidate;
                    break;
                }
            }
        }

        if (path != null)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif

        Debug.LogError("Menu: couldn't find a scene called '" + sceneNameOrPath +
                       "'. Check the scene name on the menu component.");
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
