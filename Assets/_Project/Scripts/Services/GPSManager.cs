using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class GPSManager : MonoBehaviour
{
    public static GPSManager Instance { get; private set; }

    [SerializeField] public MapLoader mapLoader;
    [SerializeField] public MapPinManager pinManager;
    [SerializeField] QuestMapController questMap;

    [Header("Editor Mock Coordinates")]
    public float testLatitude = 54.9783f;
    public float testLongitude = -1.6178f;

    [Header("Tracking")]
    [SerializeField] private float updateIntervalSeconds = 2f;

    public float CurrentLatitude { get; private set; } = 54.9783f;
    public float CurrentLongitude { get; private set; } = -1.6178f;
    public bool HasFix { get; private set; }

    private void Awake()
    {
        Instance = this;
        CurrentLatitude = testLatitude;
        CurrentLongitude = testLongitude;
        EnsureQuestMap();
    }

    public void StartGPSAllocation()
    {
        StopAllCoroutines();
        StartCoroutine(InitializeGPS());
    }

    private IEnumerator InitializeGPS()
    {
        float latitude;
        float longitude;

        if (pinManager == null)
            pinManager = FindFirstObjectByType<MapPinManager>();

        EnsureQuestMap();

        if (Debug.isDebugBuild && RuntimeDebugTools.IsLocationOverrideActive)
        {
            latitude = RuntimeDebugTools.OverrideLatitude;
            longitude = RuntimeDebugTools.OverrideLongitude;
            ApplyLocation(latitude, longitude);
            OpenOrRefreshMap(latitude, longitude);
            SpawnQuestPins();
            StartCoroutine(TrackLocation());
            yield break;
        }

#if UNITY_EDITOR
        Debug.Log("Running in Unity Editor. Using mock coordinates.");
        latitude = testLatitude;
        longitude = testLongitude;
#else
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);
            while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
                yield return new WaitForSeconds(0.5f);
        }
#endif

        if (!Input.location.isEnabledByUser)
        {
            Debug.LogError("GPS is turned off in system settings.");
            yield break;
        }

        Input.location.Start(10f, 10f);

        int maxWait = 20;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1);
            maxWait--;
        }

        if (maxWait < 1 || Input.location.status == LocationServiceStatus.Failed)
        {
            Debug.LogError("GPS initialization failed or timed out.");
            yield break;
        }

        latitude = Input.location.lastData.latitude;
        longitude = Input.location.lastData.longitude;
#endif

        ApplyLocation(latitude, longitude);
        OpenOrRefreshMap(latitude, longitude);
        SpawnQuestPins();
        StartCoroutine(TrackLocation());
        yield return null;
    }

    IEnumerator TrackLocation()
    {
        while (true)
        {
            yield return new WaitForSeconds(updateIntervalSeconds);

            if (Debug.isDebugBuild && RuntimeDebugTools.IsLocationOverrideActive)
            {
                ApplyLocation(RuntimeDebugTools.OverrideLatitude, RuntimeDebugTools.OverrideLongitude);
            }
            else
            {
#if UNITY_EDITOR
                ApplyLocation(testLatitude, testLongitude);
#else
                if (Input.location.status == LocationServiceStatus.Running)
                    ApplyLocation(Input.location.lastData.latitude, Input.location.lastData.longitude);
#endif
            }

            if (questMap != null && questMap.IsMapReady)
                questMap.UpdatePlayerLocation(CurrentLatitude, CurrentLongitude);

            if (pinManager != null)
                pinManager.UpdateProximity(CurrentLatitude, CurrentLongitude);
        }
    }

    void ApplyLocation(float latitude, float longitude)
    {
        CurrentLatitude = latitude;
        CurrentLongitude = longitude;
        HasFix = true;
    }

    public void ApplyDebugLocation(float latitude, float longitude)
    {
        if (!Debug.isDebugBuild)
            return;

        ApplyLocation(latitude, longitude);
        OpenOrRefreshMap(latitude, longitude);
        SpawnQuestPins();

        if (questMap != null && questMap.IsMapReady)
            questMap.UpdatePlayerLocation(latitude, longitude);
        if (pinManager != null)
            pinManager.UpdateProximity(latitude, longitude);
    }

    public void RestartAfterDebugOverride()
    {
        if (!Debug.isDebugBuild)
            return;

        StartGPSAllocation();
    }

    void OpenOrRefreshMap(float latitude, float longitude)
    {
        EnsureQuestMap();

        if (questMap != null)
        {
            questMap.ShowAt(latitude, longitude);
            return;
        }

        if (mapLoader != null)
            mapLoader.LoadMap(latitude, longitude);
    }

    void SpawnQuestPins()
    {
        if (QuestManager.Instance == null)
            return;

        if (questMap != null)
        {
            if (questMap.IsMapReady)
                questMap.SpawnQuestPins(QuestManager.Instance.Quests);
            return;
        }

        if (pinManager == null)
            return;

        pinManager.zoomLevel = mapLoader != null ? mapLoader.zoomLevel : pinManager.zoomLevel;
        pinManager.SpawnAllQuestPins(CurrentLatitude, CurrentLongitude, QuestManager.Instance.Quests);
    }

    void EnsureQuestMap()
    {
        if (questMap == null)
            questMap = FindFirstObjectByType<QuestMapController>();

        if (questMap == null)
        {
            Debug.LogError("[GPS] QuestMapController missing from the scene.");
            return;
        }

        RawImage raw = mapLoader != null ? mapLoader.mapRawImage : null;
        ARPopupController popup = pinManager != null ? pinManager.arPopup : FindFirstObjectByType<ARPopupController>();
        Material mat = Resources.Load<Material>("Mapbox/ElevatedTerrainMaterial");
        questMap.BindReferences(raw, popup, mat);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
