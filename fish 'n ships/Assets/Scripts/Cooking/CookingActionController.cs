using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * FISH AND SHIPS - COOKING ACTION NOTES
 *
 * Ingredients are assumed to be supplied correctly for now. This file does
 * not decide whether the player is holding an item or how inventory works.
 * A future inventory/carrying system can call the public Start... methods.
 *
 * CUTTING
 *   - The player draws a shape corresponding to the ingredient over the
 *     cutting board.
 *   - A blue outline/target shape will eventually be displayed directly over
 *     the cutting board.
 *   - The blue outline is always visible during the action; debug mode only
 *     toggles the visibility of the larger hit points.
 *   - The points may be hit in any order. The cut completes when enough unique
 *     target points have been hit.
 *   - Available debug shapes are a squished oval fish, lemon half-circle,
 *     vegetable square, and unique star fish.
 *
 * FRYING
 *   - The ingredient must stay in the fryer for a specific amount of time.
 *   - The thermometer progresses through white, yellow, orange, and red.
 *   - White, yellow, and orange each last 20 seconds. Red continues until
 *     the player removes the item.
 *   - Orange is the valid removal/serving window. Removing it during white or
 *     yellow means it is not ready; removing it during red burns it.
 *
 * PAN COOKING / GRILLING
 *   - An indicator shows when the pan needs to be shaken. It waits 2 seconds,
 *     then wiggles for the shake window.
 *   - Each shake request has a 20-second window, with at least 30 seconds
 *     between requests. The player must re-select the pan before shaking.
 *   - When the pan indicator appears, the player shakes the mouse in any
 *     direction. Four clear reversals count as one successful shake; movement
 *     strength is not the important part.
 *   - Three successful shakes finish the item.
 *   - Missing three shake opportunities overcooks and burns the item.
 *
 * TACO / SUSHI ASSEMBLY
 *   - The player places the required items on the plate.
 *   - Once all items are placed, the player rolls the dish using upward mouse
 *     wheel movement at a target rate.
 *   - Tacos have a wide, centered allowed rate window. Sushi has a smaller
 *     allowed rate window positioned higher on the speed meter.
 *   - The dish is complete after the average-speed marker remains inside the
 *     blue window for 10 continuous seconds.
 *   - Debug mode uses four clicks on a temporary Place Item button to stand in
 *     for four placed ingredients.
 *   - A vertical speed meter shows the current average scroll speed, with a
 *     blue valid-speed window. The top is fast and the bottom is slow.
 *
 * This is a prototype controller. It uses simple OnGUI text and temporary
 * mouse/keyboard input so the mechanics can be tested before final visuals,
 * stations, carrying, and inventory are added.
 */

public class CookingActionController : MonoBehaviour
{
    public enum CookingAction
    {
        None,
        Cutting,
        Frying,
        PanCooking,
        Assembly
    }

    public enum AssemblyDish
    {
        Taco,
        Sushi
    }

    public enum HeatColor
    {
        White,
        Yellow,
        Orange,
        Red
    }

    public enum CutShape
    {
        StandardFish,
        LemonHalfCircle,
        VegetableSquare,
        UniqueStarFish
    }

    [Serializable]
    public class CutPoint
    {
        [Range(0f, 1f)] public float x;
        [Range(0f, 1f)] public float y;

        public CutPoint(float x, float y)
        {
            this.x = x;
            this.y = y;
        }
    }

    [Header("Prototype testing")]
    public bool showDebugGUI = true;
    [Header("Player-facing minigame visuals")]
    [Tooltip("Keep the cutting guide, thermometer, pan signal, and rolling meter visible during gameplay.")]
    public bool showCookingGameplayUI = true;
    [Tooltip("When enabled, the cutting points are visible. The blue outline remains visible either way.")]
    public bool showCuttingPoints = true;
    public bool startCuttingOnStart;
    public CookingAction debugActionOnStart = CookingAction.None;
    public AssemblyDish debugAssemblyDish = AssemblyDish.Taco;
    public string debugIngredientName = "test ingredient";

    [Header("Cutting")]
    public CutShape cutShape = CutShape.StandardFish;
    [Tooltip("Normalized points that define the blue target shape. They may be hit in any order.")]
    public List<CutPoint> cuttingTarget = new List<CutPoint>
    {
        new CutPoint(0.15f, 0.50f),
        new CutPoint(0.30f, 0.30f),
        new CutPoint(0.50f, 0.20f),
        new CutPoint(0.70f, 0.30f),
        new CutPoint(0.85f, 0.50f),
        new CutPoint(0.70f, 0.70f),
        new CutPoint(0.50f, 0.80f),
        new CutPoint(0.30f, 0.70f),
        new CutPoint(0.15f, 0.50f)
    };
    [Min(1f)] public float cutPointTolerancePixels = 20f;
    [Min(1f)] public float cutDebugPointRadiusPixels = 18f;
    [Min(0.5f)] public float cutDebugLineWidthPixels = 5f;
    [Min(100f)] public float cutTargetSizePixels = 420f;
    [Range(0.1f, 1f)] public float requiredCutProgress = 0.85f;

    [Header("Frying and rice")]
    [Min(0.1f)] public float whiteHeatSeconds = 20f;
    [Min(0.1f)] public float yellowHeatSeconds = 20f;
    [Min(0.1f)] public float orangeHeatSeconds = 20f;
    [Tooltip("Normalized screen position of the thermometer center. Change this to place it above the cooking station.")]
    public Vector2 thermometerPosition = new Vector2(0.82f, 0.50f);
    public Vector2 thermometerSize = new Vector2(55f, 230f);
    [Range(0.1f, 1f)] public float thermometerDisplayScale = 0.3f;

    [Header("Pan cooking and grilling")]
    [Min(0.1f)] public float secondsBetweenShakeRequests = 30f;
    [Min(0.1f)] public float shakeWindowSeconds = 20f;
    [Min(0f)] public float shakeSignalDelaySeconds = 2f;
    [Min(1)] public int shakesRequired = 3;
    [Min(1)] public int missedShakesBeforeBurning = 3;
    [Min(1f)] public float mouseMovementForHalfShake = 10f;
    [Tooltip("Normalized screen position of the pan icon center. Change this to place it above the pan station.")]
    public Vector2 panSignalPosition = new Vector2(0.65f, 0.50f);
    public Vector2 panSignalSize = new Vector2(150f, 90f);
    [Min(0.05f)] public float panSignalSlideDistance = 25f;
    [Min(0.1f)] public float panSignalSlideSpeed = 1.5f;

    [Header("Taco and sushi rolling")]
    [Min(0.1f)] public float requiredRollHoldSeconds = 3f;
    [Tooltip("Wide window centered on the meter: 25 to 75 when the display maximum is 100.")]
    [Min(0.1f)] public float tacoMinimumRollRate = 0.25f;
    [Min(0.1f)] public float tacoMaximumRollRate = 0.75f;
    [Tooltip("Narrower window toward the upper center: 55 to 70 when the display maximum is 100.")]
    [Min(0.1f)] public float sushiMinimumRollRate = 0.45f;
    [Min(0.1f)] public float sushiMaximumRollRate = 0.70f;
    public bool assemblyDebugClickMode = true;
    [Min(0.1f)] public float scrollSpeedDisplayMaximum = 1f;
    [Min(0.1f)] public float scrollAverageSmoothing = 8f;
    [Tooltip("Lower values make the average scroll-speed circle fall more slowly when the wheel pauses.")]
    [Min(0.01f)] public float scrollAverageRelease = 0.75f;

    public CookingAction CurrentAction { get; private set; } = CookingAction.None;
    public HeatColor CurrentHeatColor { get; private set; } = HeatColor.White;
    public bool ActionSucceeded { get; private set; }
    public bool ActionBurned { get; private set; }
    public bool IsWaitingForShake { get; private set; }
    public int CompletedShakes => completedShakes; // (Brandon) read by GameGuideHUD
    public bool PanSelected => panSelected;          // (Brandon) read by GameGuideHUD

    [Header("World UI anchors")]
    [Tooltip("The station currently associated with the active cooking UI.")]
    public Transform actionWorldAnchor;
    [Min(0f)] public float actionUIHeight = 2.5f;

    private string currentIngredientName = "ingredient";
    private float actionTimer;
    private int completedCutPoints;
    private readonly HashSet<int> completedCutPointIndices = new HashSet<int>();
    private bool wasDrawing;

    private int completedShakes;
    private int missedShakes;
    private float nextShakeRequestTime;
    private float shakeWindowEndTime;
    private float shakeRequestStartTime;
    private bool panSelected;
    private int shakeDirectionChanges;
    private Vector2 previousMouseDelta;
    private bool hasPreviousMouseDelta;

    private AssemblyDish currentAssemblyDish;
    private readonly HashSet<string> placedAssemblyItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> requiredAssemblyItems = new List<string>();
    private float rollHoldTime;
    private float averageScrollSpeed;
    private int debugAssemblyPlacedCount;

    private void Start()
    {
        if (debugActionOnStart != CookingAction.None)
        {
            StartDebugAction();
        }
        else if (startCuttingOnStart)
        {
            StartCutting(debugIngredientName);
        }
    }

    private void Update()
    {
        HandleDebugInput();

        if (ActionSucceeded || ActionBurned)
        {
            return;
        }

        switch (CurrentAction)
        {
            case CookingAction.Cutting:
                UpdateCutting();
                break;
            case CookingAction.Frying:
                UpdateTimedCooking();
                break;
            case CookingAction.PanCooking:
                UpdatePanCooking();
                break;
            case CookingAction.Assembly:
                UpdateAssembly();
                break;
        }
    }

    private void StartDebugAction()
    {
        switch (debugActionOnStart)
        {
            case CookingAction.Cutting:
                StartCutting(debugIngredientName);
                break;
            case CookingAction.Frying:
                StartFrying(debugIngredientName);
                break;
            case CookingAction.PanCooking:
                StartPanCooking(debugIngredientName);
                break;
            case CookingAction.Assembly:
                StartAssembly(debugAssemblyDish);
                break;
        }
    }

    private void HandleDebugInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        // Temporary assembly controls. The eventual carrying system should
        // call PlaceAssemblyItem instead of using these number keys.
        if (CurrentAction == CookingAction.Assembly)
        {
            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                PlaceAssemblyItem(currentAssemblyDish == AssemblyDish.Sushi ? "cut fish" : "tortilla");
            }

            if (keyboard.digit2Key.wasPressedThisFrame)
            {
                PlaceAssemblyItem(currentAssemblyDish == AssemblyDish.Sushi ? "cooked rice" : "cooked fish");
            }

            if (keyboard.digit3Key.wasPressedThisFrame)
            {
                PlaceAssemblyItem(currentAssemblyDish == AssemblyDish.Sushi ? "cooked vegetable" : "cooked rice");
            }

            if (keyboard.digit4Key.wasPressedThisFrame)
            {
                PlaceAssemblyItem("seaweed");
            }
        }
    }

    public void StartCutting(string ingredientName)
    {
        BeginAction(CookingAction.Cutting, ingredientName);
        LoadSelectedCutShape();
        completedCutPoints = 0;
        completedCutPointIndices.Clear();
        wasDrawing = false;
    }

    public void StartFrying(string ingredientName, float cookTimeSeconds = -1f)
    {
        BeginAction(CookingAction.Frying, ingredientName);
        CurrentHeatColor = HeatColor.White;
    }

    public void StartPanCooking(string ingredientName)
    {
        BeginAction(CookingAction.PanCooking, ingredientName);
        completedShakes = 0;
        missedShakes = 0;
        IsWaitingForShake = false;
        nextShakeRequestTime = secondsBetweenShakeRequests;
        shakeRequestStartTime = 0f;
        panSelected = false;
        shakeDirectionChanges = 0;
        previousMouseDelta = Vector2.zero;
        hasPreviousMouseDelta = false;
    }

    public void StartAssembly(AssemblyDish dish)
    {
        BeginAction(CookingAction.Assembly, dish == AssemblyDish.Sushi ? "sushi" : "fish tacos");
        currentAssemblyDish = dish;
        placedAssemblyItems.Clear();
        requiredAssemblyItems.Clear();
        rollHoldTime = 0f;
        averageScrollSpeed = 0f;
        debugAssemblyPlacedCount = 0;

        if (dish == AssemblyDish.Sushi)
        {
            requiredAssemblyItems.Add("cut fish");
            requiredAssemblyItems.Add("cooked rice");
            requiredAssemblyItems.Add("cooked vegetable");
            requiredAssemblyItems.Add("seaweed");
        }
        else
        {
            requiredAssemblyItems.Add("tortilla");
            requiredAssemblyItems.Add("cooked fish");
            requiredAssemblyItems.Add("cooked rice");
        }
    }

    // Starts the rolling phase after an AssemblyStation has already combined
    // the complete ingredient set into an open taco or open sushi.
    public void StartAssemblyRolling(AssemblyDish dish)
    {
        StartAssembly(dish);

        placedAssemblyItems.Clear();
        foreach (string requiredItem in requiredAssemblyItems)
        {
            placedAssemblyItems.Add(requiredItem);
        }

        debugAssemblyPlacedCount = requiredAssemblyItems.Count;
    }

    // The future inventory system can call this whenever an item is placed on
    // the plate. Names are compared case-insensitively.
    public bool PlaceAssemblyItem(string itemName)
    {
        if (CurrentAction != CookingAction.Assembly || string.IsNullOrWhiteSpace(itemName))
        {
            return false;
        }

        foreach (string requiredItem in requiredAssemblyItems)
        {
            if (string.Equals(requiredItem, itemName.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                placedAssemblyItems.Add(requiredItem);
                return true;
            }
        }

        return false;
    }

    // Temporary test interaction. The future inventory system can call
    // PlaceAssemblyItem directly instead.
    public void RegisterDebugAssemblyClick()
    {
        if (CurrentAction != CookingAction.Assembly || !assemblyDebugClickMode)
        {
            return;
        }

        if (debugAssemblyPlacedCount < requiredAssemblyItems.Count)
        {
            PlaceAssemblyItem(requiredAssemblyItems[debugAssemblyPlacedCount]);
            debugAssemblyPlacedCount++;
        }
    }

    // Call this when the player re-selects the pan or grill during its shake
    // window. Selecting it is intentionally separate from starting cooking.
    public void SelectPanForShaking()
    {
        if (CurrentAction == CookingAction.PanCooking && IsWaitingForShake)
        {
            panSelected = true;
            previousMouseDelta = Vector2.zero;
            hasPreviousMouseDelta = false;
            shakeDirectionChanges = 0;
        }
    }

    public void DeselectPan()
    {
        panSelected = false;
    }

    public void RemoveTimedItem()
    {
        if (CurrentAction != CookingAction.Frying)
        {
            return;
        }

        if (CurrentHeatColor == HeatColor.Orange)
        {
            CompleteAction();
        }
        else if (CurrentHeatColor == HeatColor.Red)
        {
            BurnAction();
        }
        else
        {
            Debug.Log("The item is not ready yet. Remove it during the orange window.", this);
        }
    }

    public void TakePan()
    {
        if (CurrentAction != CookingAction.PanCooking)
        {
            return;
        }

        if (completedShakes >= shakesRequired)
        {
            CompleteAction();
        }
        else
        {
            Debug.Log("The item needs more successful shakes before it can be removed.", this);
        }
    }

    public void ResetAction()
    {
        CurrentAction = CookingAction.None;
        ActionSucceeded = false;
        ActionBurned = false;
        IsWaitingForShake = false;
        actionWorldAnchor = null;
    }

    public void SetActionAnchor(Transform anchor)
    {
        actionWorldAnchor = anchor;
    }

    private void BeginAction(CookingAction action, string ingredientName)
    {
        CurrentAction = action;
        currentIngredientName = string.IsNullOrWhiteSpace(ingredientName) ? "ingredient" : ingredientName;
        actionTimer = 0f;
        ActionSucceeded = false;
        ActionBurned = false;
    }

    private void UpdateCutting()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || cuttingTarget == null || cuttingTarget.Count == 0)
        {
            return;
        }

        bool drawing = mouse.leftButton.isPressed;
        if (drawing)
        {
            Vector2 mousePosition = mouse.position.ReadValue();
            TryAdvanceCut(mousePosition);
        }

        if (wasDrawing && !drawing && completedCutPoints > 0)
        {
            Debug.Log($"Cut progress: {GetCutProgress():P0}", this);
        }

        wasDrawing = drawing;
        if (GetCutProgress() >= requiredCutProgress)
        {
            CompleteAction();
        }
    }

    private void TryAdvanceCut(Vector2 mousePosition)
    {
        if (cuttingTarget == null || cuttingTarget.Count == 0)
        {
            return;
        }

        // Mouse.current uses a bottom-left origin, while OnGUI uses a
        // top-left origin. Convert the mouse position before comparing it to
        // the points drawn by OnGUI.
        Vector2 guiMousePosition = new Vector2(mousePosition.x, Screen.height - mousePosition.y);
        // Points are intentionally not direction-locked. The player can trace
        // the shape in any order and each point only counts once.
        for (int i = 0; i < cuttingTarget.Count; i++)
        {
            if (completedCutPointIndices.Contains(i))
            {
                continue;
            }

            Vector2 targetPoint = GetCutScreenPoint(cuttingTarget[i]);
            if (Vector2.Distance(guiMousePosition, targetPoint) <= cutPointTolerancePixels)
            {
                completedCutPointIndices.Add(i);
                completedCutPoints++;
            }
        }
    }

    private float GetCutProgress()
    {
        if (cuttingTarget == null || cuttingTarget.Count == 0)
        {
            return 0f;
        }

        return (float)completedCutPoints / cuttingTarget.Count;
    }

    private Vector2 GetCutScreenPoint(CutPoint point)
    {
        // Keep the drawing area square. Using separate percentages of the
        // screen width and height was making every shape vertically distorted.
        float size = Mathf.Min(
            cutTargetSizePixels,
            Screen.width * 0.80f,
            Screen.height * 0.55f);

        float left = (Screen.width - size) * 0.5f;
        float top = (Screen.height - size) * 0.5f;

        return new Vector2(
            left + point.x * size,
            top + point.y * size);
    }

    private void LoadSelectedCutShape()
    {
        cuttingTarget.Clear();

        switch (cutShape)
        {
            case CutShape.StandardFish:
                AddEllipseShape(16, 0.50f, 0.50f, 0.36f, 0.20f);
                break;
            case CutShape.LemonHalfCircle:
                AddLemonHalfCircleShape();
                break;
            case CutShape.VegetableSquare:
                AddSquareShape();
                break;
            case CutShape.UniqueStarFish:
                AddStarShape();
                break;
        }
    }

    private void AddEllipseShape(int pointCount, float centerX, float centerY, float radiusX, float radiusY)
    {
        for (int i = 0; i < pointCount; i++)
        {
            float angle = (Mathf.PI * 2f * i) / pointCount;
            cuttingTarget.Add(new CutPoint(
                centerX + Mathf.Cos(angle) * radiusX,
                centerY + Mathf.Sin(angle) * radiusY));
        }

        cuttingTarget.Add(new CutPoint(cuttingTarget[0].x, cuttingTarget[0].y));
    }

    private void AddLemonHalfCircleShape()
    {
        const float centerX = 0.50f;
        const float baselineY = 0.68f;
        const float radiusX = 0.35f;
        const float radiusY = 0.40f;
        const int arcPointCount = 10;

        for (int i = 0; i <= arcPointCount; i++)
        {
            float angle = Mathf.PI - (Mathf.PI * i / arcPointCount);
            cuttingTarget.Add(new CutPoint(
                centerX + Mathf.Cos(angle) * radiusX,
                baselineY - Mathf.Sin(angle) * radiusY));
        }

        cuttingTarget.Add(new CutPoint(centerX - radiusX, baselineY));
    }

    private void AddSquareShape()
    {
        cuttingTarget.Add(new CutPoint(0.22f, 0.25f));
        cuttingTarget.Add(new CutPoint(0.78f, 0.25f));
        cuttingTarget.Add(new CutPoint(0.78f, 0.75f));
        cuttingTarget.Add(new CutPoint(0.22f, 0.75f));
        cuttingTarget.Add(new CutPoint(0.22f, 0.25f));
    }

    private void AddStarShape()
    {
        const float centerX = 0.50f;
        const float centerY = 0.50f;
        const float outerRadius = 0.38f;
        const float innerRadius = 0.17f;
        const int pointCount = 10;

        for (int i = 0; i < pointCount; i++)
        {
            float angle = -Mathf.PI / 2f + (Mathf.PI * 2f * i / pointCount);
            float radius = i % 2 == 0 ? outerRadius : innerRadius;
            cuttingTarget.Add(new CutPoint(
                centerX + Mathf.Cos(angle) * radius,
                centerY + Mathf.Sin(angle) * radius));
        }

        cuttingTarget.Add(new CutPoint(cuttingTarget[0].x, cuttingTarget[0].y));
    }

    private void UpdateTimedCooking()
    {
        actionTimer += Time.deltaTime;

        if (actionTimer >= whiteHeatSeconds + yellowHeatSeconds + orangeHeatSeconds)
        {
            CurrentHeatColor = HeatColor.Red;
        }
        else if (actionTimer >= whiteHeatSeconds + yellowHeatSeconds)
        {
            CurrentHeatColor = HeatColor.Orange;
        }
        else if (actionTimer >= whiteHeatSeconds)
        {
            CurrentHeatColor = HeatColor.Yellow;
        }
        else
        {
            CurrentHeatColor = HeatColor.White;
        }
    }

    private void UpdatePanCooking()
    {
        actionTimer += Time.deltaTime;

        if (completedShakes >= shakesRequired)
        {
            IsWaitingForShake = false;
            return;
        }

        if (!IsWaitingForShake && actionTimer >= nextShakeRequestTime)
        {
            IsWaitingForShake = true;
            panSelected = false;
            shakeRequestStartTime = actionTimer;
            shakeWindowEndTime = actionTimer + shakeWindowSeconds;
            shakeDirectionChanges = 0;
            previousMouseDelta = Vector2.zero;
            hasPreviousMouseDelta = false;
        }

        if (IsWaitingForShake)
        {
            if (!panSelected)
            {
                return;
            }

            // Selecting the station starts the shake window. From here, any
            // clear back-and-forth mouse movement counts; the user does not
            // need to hold the mouse button or press a second key.
            if (DetectShake())
            {
                completedShakes++;
                IsWaitingForShake = false;
                panSelected = false;
                nextShakeRequestTime = actionTimer + secondsBetweenShakeRequests;
                Debug.Log($"Successful shake {completedShakes}/{shakesRequired}.", this);
            }
            else if (actionTimer >= shakeWindowEndTime)
            {
                missedShakes++;
                IsWaitingForShake = false;
                panSelected = false;
                nextShakeRequestTime = actionTimer + secondsBetweenShakeRequests;
                Debug.Log($"Missed shake {missedShakes}/{missedShakesBeforeBurning}.", this);

                if (missedShakes >= missedShakesBeforeBurning)
                {
                    BurnAction();
                }
            }
        }
    }

    private bool DetectShake()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return false;
        }

        Vector2 delta = mouse.delta.ReadValue();
        if (delta.magnitude < mouseMovementForHalfShake)
        {
            return false;
        }

        // Use the direction of the full 2D movement, so horizontal, vertical,
        // and diagonal shaking all work. A reversal is one half-shake.
        if (hasPreviousMouseDelta && Vector2.Dot(delta.normalized, previousMouseDelta.normalized) < -0.25f)
        {
            shakeDirectionChanges++;
        }

        previousMouseDelta = delta;
        hasPreviousMouseDelta = true;
        // Four reversals is roughly two back-and-forth motions. More movement
        // is fine, but force and exact direction are intentionally irrelevant.
        return shakeDirectionChanges >= 4;
    }

    private void UpdateAssembly()
    {
        if (assemblyDebugClickMode && placedAssemblyItems.Count < requiredAssemblyItems.Count)
        {
            averageScrollSpeed = 0f;
            return;
        }

        if (placedAssemblyItems.Count < requiredAssemblyItems.Count)
        {
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        float scroll = mouse.scroll.ReadValue().y / 120f;
        float instantScrollRate = scroll > 0f
            ? scroll / Mathf.Max(Time.deltaTime, 0.0001f)
            : 0f;
        float targetAverageSpeed = Mathf.Clamp01(instantScrollRate / scrollSpeedDisplayMaximum);
        // Scrolling should respond quickly, but pauses should release slowly.
        // Using one smoothing value for both directions made the marker
        // repeatedly rubber-band back to zero between wheel events.
        float smoothingRate = targetAverageSpeed > averageScrollSpeed
            ? scrollAverageSmoothing
            : scrollAverageRelease;
        averageScrollSpeed = Mathf.Lerp(
            averageScrollSpeed,
            targetAverageSpeed,
            1f - Mathf.Exp(-smoothingRate * Time.deltaTime));

        float minimumAllowedRate = GetMinimumRollRate();
        float maximumAllowedRate = GetMaximumRollRate();
        bool speedIsInsideBlueWindow =
            averageScrollSpeed >= minimumAllowedRate / scrollSpeedDisplayMaximum &&
            averageScrollSpeed <= maximumAllowedRate / scrollSpeedDisplayMaximum;

        if (speedIsInsideBlueWindow)
        {
            rollHoldTime += Time.deltaTime;
        }
        else
        {
            rollHoldTime = 0f;
        }

        if (rollHoldTime >= requiredRollHoldSeconds)
        {
            CompleteAction();
        }
    }

    private float GetMinimumRollRate()
    {
        return currentAssemblyDish == AssemblyDish.Sushi
            ? sushiMinimumRollRate
            : tacoMinimumRollRate;
    }

    private float GetMaximumRollRate()
    {
        return currentAssemblyDish == AssemblyDish.Sushi
            ? sushiMaximumRollRate
            : tacoMaximumRollRate;
    }

    private void CompleteAction()
    {
        ActionSucceeded = true;
        ActionBurned = false;
        IsWaitingForShake = false;
        Debug.Log($"Completed cooking action: {currentIngredientName}", this);
    }

    private void BurnAction()
    {
        ActionSucceeded = false;
        ActionBurned = true;
        IsWaitingForShake = false;
        Debug.Log($"Burned cooking action: {currentIngredientName}", this);
    }

    private string GetStatusText()
    {
        if (ActionBurned) return "BURNED";
        if (ActionSucceeded) return "COMPLETE";

        switch (CurrentAction)
        {
            case CookingAction.Cutting:
                return $"Draw the shape: {GetCutProgress():P0}";
            case CookingAction.Frying:
                return $"Heat: {CurrentHeatColor} - pick up with F";
            case CookingAction.PanCooking:
                return IsWaitingForShake
                    ? $"SHAKE NOW: {completedShakes}/{shakesRequired}"
                    : $"Shakes: {completedShakes}/{shakesRequired}; misses: {missedShakes}/{missedShakesBeforeBurning}";
            case CookingAction.Assembly:
                return placedAssemblyItems.Count < requiredAssemblyItems.Count
                    ? $"Place items: {placedAssemblyItems.Count}/{requiredAssemblyItems.Count}"
                    : $"Hold in blue window: {rollHoldTime:0.0}/{requiredRollHoldSeconds:0.0}s";
            default:
                return "No action active";
        }
    }

    private void OnGUI()
    {
        if (CurrentAction == CookingAction.None)
            return;
    
        // Debug text panel only
        if (showDebugGUI)
        {
            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 18,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = Color.white }
            };
    
            GUI.Box(
                new Rect(20f, 20f, 390f, 110f),
                $"Action: {CurrentAction}\nIngredient: {currentIngredientName}\n{GetStatusText()}",
                style);
        }
    
        // Player-facing gameplay visuals are controlled separately from debug text.
        if (!showCookingGameplayUI)
            return;

        if (CurrentAction == CookingAction.Cutting)
        {
            DrawCuttingTarget();
        }
    
        if (CurrentAction == CookingAction.Frying)
        {
            DrawThermometer();
        }
    
        if (CurrentAction == CookingAction.PanCooking)
        {
            DrawPanSignal();
        }
    
        if (CurrentAction == CookingAction.Assembly)
        {
            DrawRollSpeedMeter();
    
            // Keep this temporary testing button hidden with debug mode.
            if (showDebugGUI &&
                assemblyDebugClickMode &&
                placedAssemblyItems.Count < requiredAssemblyItems.Count)
            {
                if (GUI.Button(
                    new Rect(Screen.width * 0.5f - 110f, Screen.height - 100f, 220f, 55f),
                    $"Place item ({placedAssemblyItems.Count + 1}/4)"))
                {
                    RegisterDebugAssemblyClick();
                }
            }
        }
    }

    private void DrawCuttingTarget()
    {
        Color previousColor = GUI.color;
        GUI.color = new Color(0.2f, 0.65f, 1f, 0.9f);

        for (int i = 0; i < cuttingTarget.Count; i++)
        {
            Vector2 screenPoint = GetCutScreenPoint(cuttingTarget[i]);

            if (i + 1 < cuttingTarget.Count)
            {
                Vector2 nextScreenPoint = GetCutScreenPoint(cuttingTarget[i + 1]);
                DrawGuiLine(screenPoint, nextScreenPoint, cutDebugLineWidthPixels);
            }

            if (showCuttingPoints)
            {
                float diameter = cutDebugPointRadiusPixels * 2f;
                GUI.Box(new Rect(
                    screenPoint.x - cutDebugPointRadiusPixels,
                    screenPoint.y - cutDebugPointRadiusPixels,
                    diameter,
                    diameter), GUIContent.none);
            }
        }

        GUI.color = previousColor;
    }

    private void DrawGuiLine(Vector2 start, Vector2 end, float width)
    {
        Vector2 difference = end - start;
        float length = difference.magnitude;
        if (length <= 0.01f)
        {
            return;
        }

        Matrix4x4 previousMatrix = GUI.matrix;
        float angle = Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg;
        GUIUtility.RotateAroundPivot(angle, start);
        GUI.DrawTexture(
            new Rect(start.x, start.y - width * 0.5f, length, width),
            Texture2D.whiteTexture);
        GUI.matrix = previousMatrix;
    }

    private void DrawThermometer()
    {
        float width = thermometerSize.x * thermometerDisplayScale;
        float height = thermometerSize.y * thermometerDisplayScale;
        Vector2 center = GetWorldAnchoredGuiPosition(
            thermometerPosition,
            Vector2.zero);
        float bodyWidth = Mathf.Max(18f, width * 0.42f);
        float bulbDiameter = Mathf.Max(width * 0.78f, 34f);
        float x = center.x - bodyWidth * 0.5f;
        float y = center.y - height * 0.5f;
        float bulbX = center.x - bulbDiameter * 0.5f;
        float bulbY = y + height - bulbDiameter * 0.72f;

        Color previousColor = GUI.color;
        GUI.color = new Color(0.12f, 0.12f, 0.12f, 1f);
        GUI.DrawTexture(new Rect(x - 6f, y - 6f, bodyWidth + 12f, height + 12f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(bulbX - 6f, bulbY - 6f, bulbDiameter + 12f, bulbDiameter + 12f), Texture2D.whiteTexture);

        GUI.color = HeatColorToColor(CurrentHeatColor);
        // The body and bulb use the same color so the complete thermometer
        // visibly progresses white -> yellow -> orange -> red.
        GUI.DrawTexture(new Rect(x, y, bodyWidth, height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(bulbX, bulbY, bulbDiameter, bulbDiameter), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private Color HeatColorToColor(HeatColor heatColor)
    {
        switch (heatColor)
        {
            case HeatColor.Yellow:
                return Color.yellow;
            case HeatColor.Orange:
                return new Color(1f, 0.45f, 0f, 1f);
            case HeatColor.Red:
                return Color.red;
            default:
                return Color.white;
        }
    }

    private void DrawPanSignal()
    {
        if (!IsWaitingForShake)
        {
            return;
        }

        float elapsedSignalTime = actionTimer - shakeRequestStartTime;
        Vector2 center = GetWorldAnchoredGuiPosition(
            panSignalPosition,
            new Vector2(0f, -panSignalSize.y * 0.5f));

        // Two quick left/right passes, a short rest, then repeat while the
        // request is active. This makes the requested motion easy to read.
        float motionCycle = Mathf.Repeat(elapsedSignalTime * panSignalSlideSpeed, 3.5f);
        float slide = 0f;
        if (motionCycle < 2.5f)
        {
            slide = Mathf.Sin((motionCycle / 2.5f) * Mathf.PI * 4f) * panSignalSlideDistance;
        }

        float bodyWidth = panSignalSize.x * 0.48f;
        float bodyHeight = panSignalSize.y * 0.30f;
        float bodyX = center.x - bodyWidth * 0.5f + slide;
        float bodyY = center.y - bodyHeight * 0.15f;
        float handleWidth = panSignalSize.x * 0.42f;
        float handleHeight = Mathf.Max(10f, bodyHeight * 0.38f);

        Color previousColor = GUI.color;
        GUI.color = Color.black;
        // Simple flat pan made from exactly two black rectangles.
        GUI.DrawTexture(new Rect(bodyX, bodyY, bodyWidth, bodyHeight), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(bodyX + bodyWidth - 5f, bodyY + bodyHeight * 0.32f,
            handleWidth, handleHeight), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(center.x - 75f, center.y + panSignalSize.y * 0.30f,
            150f, 28f), "SHAKE PAN", new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            normal = { textColor = Color.white }
        });
        GUI.color = previousColor;
    }

    private Vector2 GetWorldAnchoredGuiPosition(Vector2 fallbackNormalizedPosition, Vector2 pixelOffset)
    {
        Vector2 fallback = new Vector2(
            fallbackNormalizedPosition.x * Screen.width,
            fallbackNormalizedPosition.y * Screen.height);

        if (actionWorldAnchor == null || Camera.main == null)
            return fallback + pixelOffset;

        Vector3 worldPoint = actionWorldAnchor.position + Vector3.up * actionUIHeight;
        Vector3 screenPoint = Camera.main.WorldToScreenPoint(worldPoint);

        if (screenPoint.z <= 0f)
            return fallback + pixelOffset;

        return new Vector2(screenPoint.x, Screen.height - screenPoint.y) + pixelOffset;
    }

    private void DrawRollSpeedMeter()
    {
        float barWidth = 34f;
        float barHeight = 260f;
        Vector2 center = GetWorldAnchoredGuiPosition(
            new Vector2(0.82f, 0.5f),
            new Vector2(0f, -barHeight * 0.5f));
        float barX = center.x - barWidth * 0.5f;
        float barY = center.y;
        float minimumRate = Mathf.Clamp01(GetMinimumRollRate() / scrollSpeedDisplayMaximum);
        float maximumAllowedRate = GetMaximumRollRate();
        float maximumRate = Mathf.Clamp01(maximumAllowedRate / scrollSpeedDisplayMaximum);

        Color previousColor = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(barX, barY, barWidth, barHeight), Texture2D.whiteTexture);

        float blueTop = barY + barHeight * (1f - maximumRate);
        float blueHeight = barHeight * (maximumRate - minimumRate);
        GUI.color = new Color(0.1f, 0.45f, 1f, 0.85f);
        GUI.DrawTexture(new Rect(barX, blueTop, barWidth, blueHeight), Texture2D.whiteTexture);

        float circleY = barY + barHeight * (1f - averageScrollSpeed);
        GUI.color = Color.black;
        GUI.Label(new Rect(barX - 10f, circleY - 14f, 55f, 30f), "●", new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.black }
        });
        GUI.color = Color.black;
        GUI.Label(new Rect(barX - 60f, barY - 30f, 160f, 25f), "FAST");
        GUI.Label(new Rect(barX - 60f, barY + barHeight, 160f, 25f), "SLOW");
        GUI.color = previousColor;
    }
}
