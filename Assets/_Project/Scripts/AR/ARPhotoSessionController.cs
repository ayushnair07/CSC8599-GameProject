using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Interaction.Toolkit.Samples.ARStarterAssets;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Templates.AR;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public sealed class ARPhotoSessionController : MonoBehaviour
{
    enum CoachStep
    {
        ScanSurface,
        TapToPlace,
        AdjustAndPhoto
    }

    static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

    [SerializeField] ARPhotoModelCatalog catalog;
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] ARPlaneManager planeManager;
    [SerializeField] float rotationDegreesPerPixel = 0.18f;
    [SerializeField] float minimumScaleMultiplier = 0.2f;
    [SerializeField] float maximumScaleMultiplier = 4f;

    ARPhotoUIView view;
    GameObject activeModel;
    int selectedIndex = -1;
    Vector3 fittedBaseScale = Vector3.one;
    float currentScaleMultiplier = 1f;
    bool uiVisible = true;
    bool planesVisible = true;
    CoachStep coachStep = CoachStep.ScanSurface;

    readonly List<ARPhotoModelButton> modelButtons = new List<ARPhotoModelButton>();
    ARPhotoModelButton noneButton;

    public string SelectedModelName =>
        selectedIndex < 0 ? "None" : catalog?.Get(selectedIndex)?.displayName ?? "Missing";

    public static ARPhotoSessionController EnsureOn(GameObject xrOrigin)
    {
        if (xrOrigin == null)
            return null;

        ARPhotoSessionController controller = xrOrigin.GetComponent<ARPhotoSessionController>();
        if (controller == null)
            controller = xrOrigin.AddComponent<ARPhotoSessionController>();
        return controller;
    }

    void Awake()
    {
        if (catalog == null)
            catalog = Resources.Load<ARPhotoModelCatalog>("AR/ARPhotoModelCatalog");
        if (raycastManager == null)
            raycastManager = GetComponentInChildren<ARRaycastManager>(true);
        if (planeManager == null)
            planeManager = GetComponentInChildren<ARPlaneManager>(true);
    }

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        if (planeManager != null)
            planeManager.trackablesChanged.AddListener(OnPlanesChanged);

        BeginSession();
        RefreshArUi();
    }

    void OnDisable()
    {
        if (planeManager != null)
            planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);

        DestroyActiveModel();
        uiVisible = false;
    }

    public void BeginSession()
    {
        DestroyActiveModel();
        currentScaleMultiplier = 1f;
        coachStep = CoachStep.ScanSurface;
        selectedIndex = catalog != null && catalog.Count > 0
            ? Mathf.Clamp(catalog.defaultModelIndex, 0, catalog.Count - 1)
            : -1;
    }

    public void RefreshArUi()
    {
        // AR objects are disabled between sessions, so reconnect the controls each time.
        uiVisible = true;
        DisableLegacyTemplateSystems();

        view = FindFirstObjectByType<ARPhotoUIView>(FindObjectsInactive.Include);
        if (view == null)
        {
            Debug.LogError("[AR Photo] ARPhotoUIView is missing from the AR UI Canvas.");
            return;
        }

        view.ShowAll();
        view.ExitClicked -= ExitWithoutPhoto;
        view.ExitClicked += ExitWithoutPhoto;

        BuildModelMenu();
        BindCaptureButton();
        RefreshButtonHighlights();
        UpdateCoachMessage();
        SetPlaneVisualization(activeModel == null && selectedIndex >= 0);
    }

    void BindCaptureButton()
    {
        if (view == null || view.CaptureButton == null)
        {
            Debug.LogError("[AR Photo] Capture Button is not assigned on ARPhotoUIView.");
            return;
        }

        ARPhotoCapturer capturer =
            FindFirstObjectByType<ARPhotoCapturer>(FindObjectsInactive.Include);
        if (capturer == null)
        {
            Debug.LogError("[AR Photo] ARPhotoCapturer is missing.");
            return;
        }

        capturer.captureButton = view.CaptureButton;
        capturer.captureButton.onClick.RemoveListener(capturer.TakePhoto);
        capturer.captureButton.onClick.AddListener(capturer.TakePhoto);
    }

    public void SetSelectorVisible(bool visible)
    {
        uiVisible = visible;
        if (view != null)
            view.SetVisible(visible);
    }

    void Update()
    {
        if (!uiVisible)
            return;

        if (selectedIndex >= 0 && activeModel == null && HasAnyPlane())
            SetCoachStep(CoachStep.TapToPlace);

        if (selectedIndex < 0 || raycastManager == null)
            return;

        IReadOnlyList<ETouch> touches = ETouch.activeTouches;
        if (touches.Count == 0 || IsOverUi())
            return;

        if (activeModel == null)
        {
            if (touches.Count == 1 && touches[0].phase == TouchPhase.Began)
                TryPlaceSelectedModel(touches[0].screenPosition);
            return;
        }

        if (touches.Count == 1 && touches[0].phase == TouchPhase.Moved)
        {
            activeModel.transform.Rotate(
                Vector3.up,
                -touches[0].delta.x * rotationDegreesPerPixel,
                Space.World);
        }
        else if (touches.Count >= 2)
        {
            ETouch first = touches[0];
            ETouch second = touches[1];
            float previousDistance = Vector2.Distance(
                first.screenPosition - first.delta,
                second.screenPosition - second.delta);
            float currentDistance = Vector2.Distance(first.screenPosition, second.screenPosition);

            if (previousDistance > 0.01f)
            {
                currentScaleMultiplier = Mathf.Clamp(
                    currentScaleMultiplier * currentDistance / previousDistance,
                    minimumScaleMultiplier,
                    maximumScaleMultiplier);
                ApplyScale();
            }
        }
    }

    static bool IsOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    void TryPlaceSelectedModel(Vector2 screenPosition)
    {
        ARPhotoModelCatalog.ModelEntry entry = catalog?.Get(selectedIndex);
        if (entry == null || entry.prefab == null)
        {
            Debug.LogWarning($"[AR Photo] No prefab assigned for model index {selectedIndex}.");
            return;
        }

        if (raycastManager == null
            || !raycastManager.Raycast(screenPosition, Hits, TrackableType.PlaneWithinPolygon))
        {
            SetCoachStep(HasAnyPlane() ? CoachStep.TapToPlace : CoachStep.ScanSurface);
            return;
        }

        Pose pose = Hits[0].pose;
        activeModel = Instantiate(
            entry.prefab,
            pose.position,
            pose.rotation * Quaternion.Euler(entry.rotationOffset));
        currentScaleMultiplier = 1f;
        FitActiveModel(entry);
        SetCoachStep(CoachStep.AdjustAndPhoto);
        SetPlaneVisualization(false);
    }

    public void SelectNone()
    {
        selectedIndex = -1;
        DestroyActiveModel();
        RefreshButtonHighlights();
        SetCoachStep(CoachStep.AdjustAndPhoto);
        SetPlaneVisualization(false);
        SoundManager.Play(SoundId.ButtonPress);
    }

    public void SelectModel(int index)
    {
        if (catalog == null || index < 0 || index >= catalog.Count)
        {
            SelectNone();
            return;
        }

        Vector3 position = default;
        Quaternion rotation = Quaternion.identity;
        bool replacePlacedModel = activeModel != null;
        if (replacePlacedModel)
        {
            position = activeModel.transform.position;
            rotation = activeModel.transform.rotation;
        }

        DestroyActiveModel();
        selectedIndex = index;
        currentScaleMultiplier = 1f;
        RefreshButtonHighlights();
        SoundManager.Play(SoundId.ButtonPress);

        ARPhotoModelCatalog.ModelEntry entry = catalog.Get(index);
        if (replacePlacedModel && entry?.prefab != null)
        {
            activeModel = Instantiate(
                entry.prefab,
                position,
                rotation * Quaternion.Euler(entry.rotationOffset));
            FitActiveModel(entry);
            SetCoachStep(CoachStep.AdjustAndPhoto);
            SetPlaneVisualization(false);
        }
        else
        {
            SetCoachStep(HasAnyPlane() ? CoachStep.TapToPlace : CoachStep.ScanSurface);
            SetPlaneVisualization(true);
        }
    }

    void BuildModelMenu()
    {
        if (view.ModelButtonContainer == null || view.ModelButtonTemplate == null)
        {
            Debug.LogError("[AR Photo] Model button container/template is not assigned.");
            return;
        }

        ClearRuntimeButtons();
        noneButton = CreateModelButton("None", null, -1);

        if (catalog == null)
            return;

        for (int i = 0; i < catalog.Count; i++)
        {
            ARPhotoModelCatalog.ModelEntry entry = catalog.Get(i);
            modelButtons.Add(entry == null
                ? null
                : CreateModelButton(entry.displayName, entry.thumbnail, i));
        }
    }

    void ClearRuntimeButtons()
    {
        for (int i = 0; i < modelButtons.Count; i++)
        {
            if (modelButtons[i] != null)
                Destroy(modelButtons[i].gameObject);
        }
        modelButtons.Clear();

        if (noneButton != null)
            Destroy(noneButton.gameObject);
        noneButton = null;
    }

    ARPhotoModelButton CreateModelButton(string label, Sprite thumbnail, int modelIndex)
    {
        ARPhotoModelButton instance =
            Instantiate(view.ModelButtonTemplate, view.ModelButtonContainer);
        instance.name = modelIndex < 0 ? "Button (None)" : $"Button ({label})";
        instance.gameObject.SetActive(true);
        instance.SetContent(label, thumbnail);

        Button button = instance.Button;
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            int capturedIndex = modelIndex;
            if (capturedIndex < 0)
                button.onClick.AddListener(SelectNone);
            else
                button.onClick.AddListener(() => SelectModel(capturedIndex));
        }

        return instance;
    }

    void RefreshButtonHighlights()
    {
        if (noneButton != null)
            noneButton.SetSelected(selectedIndex < 0);

        for (int i = 0; i < modelButtons.Count; i++)
        {
            if (modelButtons[i] != null)
                modelButtons[i].SetSelected(i == selectedIndex);
        }
    }

    void FitActiveModel(ARPhotoModelCatalog.ModelEntry entry)
    {
        if (activeModel == null || entry == null)
            return;

        // Models have different imported sizes; fit each one to its target height.
        Vector3 originalScale = activeModel.transform.localScale;
        float scaleAdjustment = entry.initialScale > 0f ? entry.initialScale : 1f;
        float targetHeight = entry.targetHeightMetres > 0f ? entry.targetHeightMetres : 0.9f;

        Renderer[] renderers = activeModel.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            if (bounds.size.y > 0.001f)
                scaleAdjustment *= targetHeight / bounds.size.y;
        }

        fittedBaseScale = originalScale * scaleAdjustment;
        ApplyScale();
    }

    void ApplyScale()
    {
        if (activeModel != null)
            activeModel.transform.localScale = fittedBaseScale * currentScaleMultiplier;
    }

    void DestroyActiveModel()
    {
        if (activeModel != null)
            Destroy(activeModel);
        activeModel = null;
    }

    void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
    {
        if (activeModel == null && selectedIndex >= 0 && HasAnyPlane())
            SetCoachStep(CoachStep.TapToPlace);
        if (planesVisible)
            ApplyPlaneVisualizationToExisting();
    }

    bool HasAnyPlane()
    {
        if (planeManager == null)
            return false;
        foreach (ARPlane _ in planeManager.trackables)
            return true;
        return false;
    }

    void SetCoachStep(CoachStep step)
    {
        coachStep = step;
        UpdateCoachMessage();
    }

    void UpdateCoachMessage()
    {
        if (view == null)
            return;

        if (selectedIndex < 0)
        {
            view.SetCoachText("No character selected — take a photo or choose one below.");
            return;
        }

        switch (coachStep)
        {
            case CoachStep.ScanSurface:
                view.SetCoachText("Move your phone slowly over a floor or table.");
                break;
            case CoachStep.TapToPlace:
                view.SetCoachText("Tap a highlighted surface to place your character.");
                break;
            default:
                view.SetCoachText("Drag to rotate · Pinch to scale · Then take a photo.");
                break;
        }
    }

    void SetPlaneVisualization(bool visible)
    {
        planesVisible = visible;
        ApplyPlaneVisualizationToExisting();
    }

    void ApplyPlaneVisualizationToExisting()
    {
        if (planeManager == null)
            return;

        foreach (ARPlane plane in planeManager.trackables)
        {
            ARPlaneMeshVisualizer visualizer = plane.GetComponent<ARPlaneMeshVisualizer>();
            if (visualizer != null) visualizer.enabled = planesVisible;
            MeshRenderer renderer = plane.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.enabled = planesVisible;
            LineRenderer line = plane.GetComponent<LineRenderer>();
            if (line != null) line.enabled = planesVisible;
        }
    }

    void DisableLegacyTemplateSystems()
    {
        foreach (ObjectSpawner spawner in GetComponentsInChildren<ObjectSpawner>(true))
        {
            spawner.enabled = false;
            foreach (Transform child in spawner.transform)
                Destroy(child.gameObject);
        }

        foreach (ARInteractorSpawnTrigger trigger
            in GetComponentsInChildren<ARInteractorSpawnTrigger>(true))
            trigger.enabled = false;

        GoalManager goal = FindFirstObjectByType<GoalManager>(FindObjectsInactive.Include);
        if (goal != null)
        {
            goal.enabled = false;
            if (goal.greetingPrompt != null) goal.greetingPrompt.SetActive(false);
            if (goal.createButton != null) goal.createButton.SetActive(false);
            if (goal.optionsButton != null) goal.optionsButton.SetActive(false);
        }

        ARTemplateMenuManager menu =
            FindFirstObjectByType<ARTemplateMenuManager>(FindObjectsInactive.Include);
        if (menu != null)
        {
            menu.enabled = false;
            if (menu.createButton != null) menu.createButton.gameObject.SetActive(false);
            if (menu.deleteButton != null) menu.deleteButton.gameObject.SetActive(false);
            if (menu.modalMenu != null) menu.modalMenu.SetActive(false);
            if (menu.objectMenu != null) menu.objectMenu.SetActive(false);
        }
    }

    void ExitWithoutPhoto()
    {
        SoundManager.Play(SoundId.ButtonPress);
        DestroyActiveModel();

        UI_Manager ui = FindFirstObjectByType<UI_Manager>();
        if (ui != null)
            ui.ExitArWithoutPhoto();
        else
            Debug.LogError("[AR Photo] UI_Manager is missing.");
    }
}
