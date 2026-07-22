using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class SystemStatusMonitor : MonoBehaviour
{
    public static SystemStatusMonitor Instance { get; private set; }

    [Header("Prefab / Scene")]
    [SerializeField] private SystemAlertPopup alertPopup;
    [SerializeField] private bool dontDestroyOnLoad = true;

    [Header("Polling")]
    [SerializeField] private float checkIntervalSeconds = 1.25f;
    [SerializeField] private bool monitorInternet = true;
    [SerializeField] private bool monitorLocation = true;

    [Header("Startup")]
    [SerializeField] private float startupGraceSeconds = 2f;

    float startTime;
    bool permissionRequestPending;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (!ShouldMonitorOnThisPlatform())
        {
            if (alertPopup == null)
                alertPopup = GetComponentInChildren<SystemAlertPopup>(true);
            if (alertPopup != null)
                alertPopup.Hide();
            enabled = false;
            gameObject.SetActive(false);
            return;
        }

        Instance = this;
        startTime = Time.unscaledTime;

        if (dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);

        if (alertPopup == null)
            alertPopup = GetComponentInChildren<SystemAlertPopup>(true);
    }

    static bool ShouldMonitorOnThisPlatform()
    {
#if UNITY_EDITOR
        return false;
#else
        return Application.platform == RuntimePlatform.Android;
#endif
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnEnable()
    {
        StartCoroutine(MonitorLoop());
    }

    void OnDisable()
    {
        StopAllCoroutines();
    }

    IEnumerator MonitorLoop()
    {
        var wait = new WaitForSecondsRealtime(Mathf.Max(0.5f, checkIntervalSeconds));
        while (enabled)
        {
            Evaluate();
            yield return wait;
        }
    }

    void Evaluate()
    {
        if (alertPopup == null)
            return;

        if (Time.unscaledTime - startTime < startupGraceSeconds)
            return;

        // Only show one warning at a time, with internet taking priority.
        if (monitorInternet && !HasInternet())
        {
            if (alertPopup.CurrentKind != SystemAlertPopup.AlertKind.NoInternet || !alertPopup.IsVisible)
            {
                alertPopup.Show(
                    SystemAlertPopup.AlertKind.NoInternet,
                    "No Internet Connection",
                    "Internet is not available. Connect to Wi‑Fi or mobile data to continue using Newcastle AR Quest.",
                    "Waiting for internet…",
                    null,
                    showPrimary: false,
                    onPrimary: null);
            }

            return;
        }

        if (monitorLocation)
        {
            if (!IsLocationServicesEnabled())
            {
                if (alertPopup.CurrentKind != SystemAlertPopup.AlertKind.LocationServicesOff || !alertPopup.IsVisible)
                {
                    alertPopup.Show(
                        SystemAlertPopup.AlertKind.LocationServicesOff,
                        "Location Turned Off",
                        "Location services are turned off on this device. Turn Location on in system settings to find nearby quests and use the map.",
                        null,
                        "Open Settings",
                        showPrimary: true,
                        onPrimary: OpenLocationSettings);
                }

                return;
            }

            if (!HasLocationPermission())
            {
                if (alertPopup.CurrentKind != SystemAlertPopup.AlertKind.LocationPermissionDenied || !alertPopup.IsVisible)
                {
                    alertPopup.Show(
                        SystemAlertPopup.AlertKind.LocationPermissionDenied,
                        "Location Permission Needed",
                        "Newcastle AR Quest needs access to your location to show nearby places and unlock AR quests. Please allow location access.",
                        null,
                        "Allow Location",
                        showPrimary: true,
                        onPrimary: RequestLocationPermission);
                }

                return;
            }
        }

        if (alertPopup.IsVisible
            && (alertPopup.CurrentKind == SystemAlertPopup.AlertKind.NoInternet
                || alertPopup.CurrentKind == SystemAlertPopup.AlertKind.LocationServicesOff
                || alertPopup.CurrentKind == SystemAlertPopup.AlertKind.LocationPermissionDenied))
        {
            alertPopup.Hide();
        }
    }

    public static bool HasInternet()
    {
        return Application.internetReachability != NetworkReachability.NotReachable;
    }

    public static bool IsLocationServicesEnabled()
    {
        return Input.location.isEnabledByUser;
    }

    public static bool HasLocationPermission()
    {
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation)
            && !Permission.HasUserAuthorizedPermission(Permission.CoarseLocation))
            return false;
#endif
#if UNITY_IOS
        if (Input.location.status == LocationServiceStatus.Failed)
            return false;
#endif
        return true;
    }

    void RequestLocationPermission()
    {
        if (permissionRequestPending)
            return;

        permissionRequestPending = true;
#if UNITY_ANDROID
        Permission.RequestUserPermission(Permission.FineLocation);
        Permission.RequestUserPermission(Permission.CoarseLocation);
#endif
#if UNITY_IOS
        if (!Input.location.isEnabledByUser)
            OpenLocationSettings();
        else if (Input.location.status == LocationServiceStatus.Stopped)
            Input.location.Start(5f, 5f);
#endif
        permissionRequestPending = false;
        StartCoroutine(ReevaluateSoon());
    }

    IEnumerator ReevaluateSoon()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        Evaluate();
    }

    void OpenLocationSettings()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = new AndroidJavaObject("android.content.Intent", "android.settings.LOCATION_SOURCE_SETTINGS"))
            {
                activity.Call("startActivity", intent);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[SystemStatus] Could not open location settings: " + ex.Message);
            Application.OpenURL("app-settings:");
        }
#elif UNITY_IOS && !UNITY_EDITOR
        Application.OpenURL("app-settings:");
#else
        Debug.Log("[SystemStatus] Open location settings (device only).");
#endif
    }
}
