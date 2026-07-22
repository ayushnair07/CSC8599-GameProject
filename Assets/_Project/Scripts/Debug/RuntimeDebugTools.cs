using System.Collections.Generic;
using UnityEngine;

// Added automatically in development builds for FPS and GPS testing.
public sealed class RuntimeDebugTools : MonoBehaviour
{
    public static RuntimeDebugTools Instance { get; private set; }

    public static bool IsLocationOverrideActive { get; private set; }
    public static float OverrideLatitude { get; private set; }
    public static float OverrideLongitude { get; private set; }

    const float FpsSamplePeriod = 0.5f;

    readonly List<QuestDefinition> locations = new List<QuestDefinition>();
    Rect windowRect = new Rect(12f, 90f, 420f, 540f);
    Vector2 scroll;
    bool panelOpen;
    float fpsTimer;
    float accumulatedUnscaledTime;
    int accumulatedFrames;
    float displayedFps;
    bool overlayVisible = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (!Debug.isDebugBuild || FindFirstObjectByType<RuntimeDebugTools>() != null)
            return;

        var host = new GameObject("[Development Debug Tools]");
        DontDestroyOnLoad(host);
        host.AddComponent<RuntimeDebugTools>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        RefreshLocations();
    }

    void Update()
    {
        accumulatedFrames++;
        accumulatedUnscaledTime += Time.unscaledDeltaTime;
        fpsTimer += Time.unscaledDeltaTime;

        if (fpsTimer >= FpsSamplePeriod)
        {
            displayedFps = accumulatedUnscaledTime > 0f
                ? accumulatedFrames / accumulatedUnscaledTime
                : 0f;
            fpsTimer = 0f;
            accumulatedFrames = 0;
            accumulatedUnscaledTime = 0f;
        }
    }

    void OnGUI()
    {
        if (!overlayVisible)
            return;

        Color previousContentColor = GUI.contentColor;
        GUI.contentColor = Color.black;

        float scale = Mathf.Max(1f, Screen.dpi > 0f ? Screen.dpi / 160f : 1f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float logicalWidth = Screen.width / scale;

        var fpsRect = new Rect(12f, 12f, 235f, 62f);
        GUI.Box(fpsRect, $"DEV BUILD  |  FPS {displayedFps:0.0}\n" +
            (IsLocationOverrideActive ? "GPS: OVERRIDE" : "GPS: DEVICE"));

        if (GUI.Button(new Rect(logicalWidth - 150f, 12f, 138f, 62f),
            panelOpen ? "Close GPS Test" : "GPS Test"))
        {
            panelOpen = !panelOpen;
            if (panelOpen && locations.Count == 0)
                RefreshLocations();
        }

        if (panelOpen)
            windowRect = GUI.Window(GetInstanceID(), windowRect, DrawWindow, "Development Location Override");

        GUI.contentColor = previousContentColor;
    }

    void DrawWindow(int id)
    {
        GUILayout.Label("Select a location. The app will ignore the phone GPS until Device GPS is selected.");

        if (GUILayout.Button("Use Device GPS", GUILayout.Height(48f)))
            ClearLocationOverride();

        if (GUILayout.Button("Refresh quest locations", GUILayout.Height(38f)))
            RefreshLocations();

        scroll = GUILayout.BeginScrollView(scroll);
        for (int i = 0; i < locations.Count; i++)
        {
            QuestDefinition quest = locations[i];
            bool selected = IsLocationOverrideActive
                && Mathf.Approximately(OverrideLatitude, quest.latitude)
                && Mathf.Approximately(OverrideLongitude, quest.longitude);

            string label = selected ? $"✓ {quest.displayName}" : quest.displayName;
            if (GUILayout.Button(label, GUILayout.Height(44f)))
                SetLocationOverride(quest.latitude, quest.longitude);
        }
        GUILayout.EndScrollView();

        GUI.DragWindow(new Rect(0f, 0f, windowRect.width, 35f));
    }

    void RefreshLocations()
    {
        locations.Clear();
        if (QuestManager.Instance == null || QuestManager.Instance.Quests == null)
            return;

        for (int i = 0; i < QuestManager.Instance.Quests.Count; i++)
        {
            QuestDefinition quest = QuestManager.Instance.Quests[i];
            if (quest != null)
                locations.Add(quest);
        }
    }

    public static void SetLocationOverride(float latitude, float longitude)
    {
        OverrideLatitude = latitude;
        OverrideLongitude = longitude;
        IsLocationOverrideActive = true;
        GPSManager.Instance?.ApplyDebugLocation(latitude, longitude);
        Debug.Log($"[DEV GPS] Override enabled: {latitude:F6}, {longitude:F6}");
    }

    public static void ClearLocationOverride()
    {
        IsLocationOverrideActive = false;
        Debug.Log("[DEV GPS] Override disabled; using device location.");
        GPSManager.Instance?.RestartAfterDebugOverride();
    }

    public static void SetOverlayVisible(bool visible)
    {
        if (Instance != null)
            Instance.overlayVisible = visible;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
