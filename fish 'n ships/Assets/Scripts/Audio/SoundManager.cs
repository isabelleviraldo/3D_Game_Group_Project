using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * FISH AND SHIPS - SOUND MANAGER (Brandon)
 *
 * Sets itself up automatically in every scene (nothing to add to scenes).
 * Sounds live in Assets/Resources/Sounds. It plays:
 *   - background music (all scenes) + ocean waves & seagulls (gameplay)
 *   - pick up / put down, button clicks
 *   - chopping, sizzling, "ding" when a cooking step finishes, sad sound when burned
 *   - order delivered chime, horn at start and at Time's Up
 *   - fishing splash, caught / got away jingles
 *   - barrel warning + hit
 * It mostly WATCHES the game (no changes needed in other scripts).
 * Anyone can also call:  SoundManager.Play("chop");
 */
public class SoundManager : MonoBehaviour
{
    static SoundManager instance;

    [Range(0f, 1f)] public float musicVolume = 0.22f;
    [Range(0f, 1f)] public float ambienceVolume = 0.3f;
    [Range(0f, 1f)] public float effectsVolume = 0.8f;

    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    AudioSource musicSource, ambienceSource, effectsSource;

    // things we watch
    readonly Dictionary<CookingActionController, CookingActionController.CookingAction> lastAction = new Dictionary<CookingActionController, CookingActionController.CookingAction>();
    readonly Dictionary<CookingActionController, bool> lastDone = new Dictionary<CookingActionController, bool>();
    readonly Dictionary<CookingActionController, bool> lastBurned = new Dictionary<CookingActionController, bool>();
    PickupItem lastHeld;
    bool watchedHolding;
    int lastScore = -1;
    bool lastGameOver;
    bool lastFishing;
    int lastBarrelCount;
    float nextSeagull;
    float nextChop;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (instance != null) return;
        GameObject go = new GameObject("SoundManager");
        DontDestroyOnLoad(go);
        go.AddComponent<SoundManager>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;

        foreach (AudioClip c in Resources.LoadAll<AudioClip>("Sounds")) clips[c.name] = c;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true; musicSource.volume = musicVolume;
        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.loop = true; ambienceSource.volume = ambienceVolume;
        effectsSource = gameObject.AddComponent<AudioSource>();

        if (clips.TryGetValue("music_loop", out AudioClip music)) { musicSource.clip = music; musicSource.Play(); }

        FishingGame.OnFishingEnded += caught => Play(caught ? "catch" : "fail");
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => ResetWatchers();
        ResetWatchers();
    }

    public static void Play(string name, float volume = 1f)
    {
        if (instance == null || string.IsNullOrEmpty(name)) return;
        if (instance.clips.TryGetValue(name, out AudioClip clip))
            instance.effectsSource.PlayOneShot(clip, volume * instance.effectsVolume);
    }

    void ResetWatchers()
    {
        lastAction.Clear(); lastDone.Clear(); lastBurned.Clear();
        lastHeld = null; watchedHolding = false; lastScore = -1; lastGameOver = false; lastFishing = false;
        lastBarrelCount = 0;
        nextSeagull = Time.unscaledTime + Random.Range(8f, 15f);

        // Ocean ambience only in gameplay scenes
        bool gameplay = FindFirstObjectByType<RoundManager>() != null;
        if (gameplay && clips.TryGetValue("ocean_ambience", out AudioClip ocean))
        {
            ambienceSource.clip = ocean;
            if (!ambienceSource.isPlaying) ambienceSource.Play();
            Play("set_horn", 0.6f); // round start
        }
        else ambienceSource.Stop();
    }

    void Update()
    {
        musicSource.volume = musicVolume;
        ambienceSource.volume = ambienceVolume;

        WatchCarrying();
        WatchCooking();
        WatchRound();
        WatchFishing();
        WatchBarrels();

        // Occasional seagull during gameplay
        if (ambienceSource.isPlaying && Time.timeScale > 0f && Time.unscaledTime > nextSeagull)
        {
            Play("seagull", 0.35f);
            nextSeagull = Time.unscaledTime + Random.Range(15f, 30f);
        }
    }

    void WatchCarrying()
    {
        PlayerCarry carry = FindFirstObjectByType<PlayerCarry>();
        if (carry == null) return;
        PickupItem held = carry.HeldItem;
        if (!watchedHolding) { lastHeld = held; watchedHolding = true; return; }
        if (held != lastHeld)
        {
            if (held != null) Play("shell_pickup", 0.7f);
            else Play("put_down", 0.9f);
            lastHeld = held;
        }
    }

    void WatchCooking()
    {
        foreach (CookingActionController c in FindObjectsByType<CookingActionController>(FindObjectsSortMode.None))
        {
            var action = c.CurrentAction;
            lastAction.TryGetValue(c, out var prevAction);
            lastDone.TryGetValue(c, out bool prevDone);
            lastBurned.TryGetValue(c, out bool prevBurned);

            if (action != prevAction && !c.ActionSucceeded && !c.ActionBurned)
            {
                if (action == CookingActionController.CookingAction.Frying ||
                    action == CookingActionController.CookingAction.PanCooking)
                    Play("sizzle", 0.6f);
            }

            // Chopping sound while drawing the cut shape
            if (action == CookingActionController.CookingAction.Cutting && !c.ActionSucceeded &&
                Mouse.current != null && Mouse.current.leftButton.isPressed && Time.unscaledTime > nextChop)
            {
                Play("chop", 0.8f);
                nextChop = Time.unscaledTime + 0.22f;
            }

            if (c.ActionSucceeded && !prevDone) Play("ding", 0.8f);
            if (c.ActionBurned && !prevBurned) Play("fail", 0.8f);

            lastAction[c] = action;
            lastDone[c] = c.ActionSucceeded;
            lastBurned[c] = c.ActionBurned;
        }
    }

    void WatchRound()
    {
        RoundManager round = RoundManager.Instance;
        if (round == null) return;
        if (lastScore >= 0 && round.Score > lastScore) Play("order_complete");
        lastScore = round.Score;

        if (RoundManager.IsGameOver && !lastGameOver) Play("set_horn");
        lastGameOver = RoundManager.IsGameOver;
    }

    void WatchFishing()
    {
        FishingGame fishing = FindFirstObjectByType<FishingGame>();
        bool now = fishing != null && fishing.IsFishing;
        if (now && !lastFishing) Play("dive_splash", 0.7f);
        lastFishing = now;
    }

    void WatchBarrels()
    {
        int count = FindObjectsByType<RollingBarrel>(FindObjectsSortMode.None).Length;
        if (count > lastBarrelCount) Play("warning", 0.5f);
        lastBarrelCount = count;
    }
}
