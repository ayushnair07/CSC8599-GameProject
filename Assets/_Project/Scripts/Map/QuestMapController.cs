using System.Collections;
using System.Collections.Generic;
using Mapbox.BaseModule.Data.Vector2d;
using Mapbox.BaseModule.Map;
using Mapbox.BaseModule.Utilities;
using Mapbox.Example.Scripts.ModuleBehaviours;
using UnityEngine;
using UnityEngine.UI;

public class QuestMapController : MonoBehaviour
{
    public static QuestMapController Instance { get; private set; }

    [Header("UI")]
    [SerializeField] RawImage mapRawImage;
    [SerializeField] ARPopupController arPopup;
    [SerializeField] Button recenterButton;

    [Header("Mapbox")]
    [SerializeField] Material defaultTileMaterial;
    [SerializeField] float initialZoom = 15f;
    [SerializeField] float cameraDistance = 280f;
    [SerializeField] int renderTextureSize = 1024;

    [Header("Markers")]
    [SerializeField] QuestWorldPin questPinPrefab;
    [SerializeField] GameObject playerMarkerPrefab;
    [SerializeField] Color availablePinColour = new Color(0.05f, 0.05f, 0.05f, 1f);
    [SerializeField] Color completedPinColour = new Color(0.15f, 0.7f, 0.25f, 1f);
    [SerializeField] Color playerColour = new Color(0.15f, 0.45f, 1f, 1f);
    // These values replace the scale saved on the marker prefabs.
    [SerializeField] float pinScale = 10f;
    [SerializeField] float playerScale = 12.5f;
    [SerializeField] [Range(0.1f, 1f)] float panSensitivity = 0.4f;

    public bool IsMapReady { get; private set; }
    public bool IsVisible { get; private set; }

    QuestMapboxHost mapHost;
    Camera mapCamera;
    RenderTexture renderTexture;
    GameObject mapRoot;
    Transform markersRoot;
    GameObject playerMarker;
    QuestMapGestureInput gestureInput;

    readonly List<QuestWorldPin> questPins = new List<QuestWorldPin>();
    readonly Dictionary<string, QuestWorldPin> pinsById = new Dictionary<string, QuestWorldPin>();

    float currentZoom;
    float initialScale = 1f;
    bool initializing;
    bool followPlayerUntilPanned;
    double pendingLat;
    double pendingLng;

    void Awake()
    {
        Instance = this;
        TryAutoBind();
    }

    void OnDestroy()
    {
        TeardownMap();
        if (Instance == this)
            Instance = null;
    }

    public void BindReferences(RawImage rawImage, ARPopupController popup, Material tileMaterial)
    {
        if (rawImage != null) mapRawImage = rawImage;
        if (popup != null) arPopup = popup;
        if (tileMaterial != null) defaultTileMaterial = tileMaterial;
        EnsureGestureInput();
    }

    void TryAutoBind()
    {
        if (mapRawImage == null)
        {
            MapLoader loader = FindFirstObjectByType<MapLoader>();
            if (loader != null)
                mapRawImage = loader.mapRawImage;
        }

        if (arPopup == null)
            arPopup = FindFirstObjectByType<ARPopupController>();

        if (defaultTileMaterial == null)
            defaultTileMaterial = Resources.Load<Material>("Mapbox/ElevatedTerrainMaterial");

        EnsureGestureInput();
    }

    void EnsureGestureInput()
    {
        if (mapRawImage == null)
            return;

        gestureInput = mapRawImage.GetComponent<QuestMapGestureInput>();
        if (gestureInput == null)
            gestureInput = mapRawImage.gameObject.AddComponent<QuestMapGestureInput>();

        gestureInput.MapController = this;
        mapRawImage.raycastTarget = true;
    }

    void EnsureRecenterButton()
    {
        if (recenterButton == null)
            return;

        recenterButton.onClick.RemoveListener(OnRecenterClicked);
        recenterButton.onClick.AddListener(OnRecenterClicked);
        recenterButton.gameObject.SetActive(true);
    }

    void OnRecenterClicked()
    {
        SoundManager.Play(SoundId.ButtonPress);
        RecenterOnPlayer();
    }

    public void Hide()
    {
        IsVisible = false;
        if (mapRoot != null)
            mapRoot.SetActive(false);
        if (mapCamera != null)
            mapCamera.enabled = false;
        if (recenterButton != null)
            recenterButton.gameObject.SetActive(false);
    }

    public void ShowAt(float latitude, float longitude)
    {
        pendingLat = latitude;
        pendingLng = longitude;
        IsVisible = true;
        followPlayerUntilPanned = true;

        if (mapRoot != null)
        {
            mapRoot.SetActive(true);
            if (mapCamera != null)
                mapCamera.enabled = true;
        }

        EnsureRecenterButton();

        if (mapRoot == null)
        {
            if (!initializing)
                StartCoroutine(BuildMapCoroutine(latitude, longitude));
            return;
        }

        if (IsMapReady)
        {
            Recenter(latitude, longitude, animateZoom: false);
            UpdatePlayerMarker(latitude, longitude);
            RefreshAllPinPositions();
        }
    }

    public void UpdatePlayerLocation(float latitude, float longitude)
    {
        if (!IsMapReady)
            return;

        UpdatePlayerMarker(latitude, longitude);

        if (followPlayerUntilPanned && IsVisible)
            Recenter(latitude, longitude, animateZoom: false);
    }

    public void SpawnQuestPins(IReadOnlyList<QuestDefinition> quests)
    {
        ClearQuestPins();
        if (!IsMapReady || quests == null || markersRoot == null)
            return;

        if (questPinPrefab == null)
        {
            Debug.LogWarning("[QuestMap] Assign questPinPrefab in the Inspector.");
            return;
        }

        for (int i = 0; i < quests.Count; i++)
        {
            QuestDefinition quest = quests[i];
            if (quest == null || string.IsNullOrEmpty(quest.id))
                continue;

            QuestWorldPin pin = Instantiate(questPinPrefab, markersRoot);
            pin.gameObject.name = "QuestPin_" + quest.id;
            pin.gameObject.SetActive(true);
            pin.transform.localScale = Vector3.one * pinScale;
            if (mapRoot != null)
                SetLayerRecursive(pin.gameObject, mapRoot.layer);
            pin.Bind(quest, availablePinColour, completedPinColour);

            questPins.Add(pin);
            pinsById[quest.id] = pin;
        }

        RefreshAllPinPositions();
        RefreshPinVisuals();
    }

    public void RefreshPinVisuals()
    {
        for (int i = 0; i < questPins.Count; i++)
        {
            if (questPins[i] != null)
                questPins[i].RefreshVisual();
        }
    }

    public void ClearQuestPins()
    {
        for (int i = 0; i < questPins.Count; i++)
        {
            if (questPins[i] != null)
                Destroy(questPins[i].gameObject);
        }

        questPins.Clear();
        pinsById.Clear();
    }

    public void RecenterOnPlayer()
    {
        if (GPSManager.Instance == null)
            return;

        followPlayerUntilPanned = true;
        Recenter(GPSManager.Instance.CurrentLatitude, GPSManager.Instance.CurrentLongitude, animateZoom: false);
    }

    public void PanByWorldHits(Vector3 dragOriginWorld, Vector3 cursorWorld)
    {
        if (!IsMapReady || mapHost == null || mapHost.MapboxMap == null)
            return;

        followPlayerUntilPanned = false;
        IMapInformation info = mapHost.MapboxMap.MapInformation;
        Transform root = mapHost.UnityContext.MapRoot;

        Vector2d oldMerc = Conversions.LatitudeLongitudeToWebMercator(
            info.ConvertPositionToLatLng(root.InverseTransformPoint(dragOriginWorld)));
        Vector2d newMerc = Conversions.LatitudeLongitudeToWebMercator(
            info.ConvertPositionToLatLng(root.InverseTransformPoint(cursorWorld)));
        Vector2d delta = newMerc - oldMerc;
        if (delta.x == 0 && delta.y == 0)
            return;

        float sensitivity = Mathf.Clamp(panSensitivity, 0.1f, 1f);
        delta = new Vector2d(delta.x * sensitivity, delta.y * sensitivity);

        Vector2d center = info.CenterMercator - delta;
        LatitudeLongitude latLng = Conversions.WebMercatorToLatLon(center);
        latLng = new LatitudeLongitude(
            System.Math.Clamp(latLng.Latitude, -85.06, 85.06),
            latLng.Longitude);

        mapHost.MapboxMap.ChangeView(latLng, currentZoom, info.Pitch, info.Bearing, info.Scale);
        RefreshAllPinPositions();
        UpdatePlayerMarkerFromGps();
    }

    public void ZoomAtScreenPoint(Vector2 screenPosition, float zoomDelta)
    {
        if (!IsMapReady || mapHost == null || mapHost.MapboxMap == null || gestureInput == null)
            return;

        followPlayerUntilPanned = false;
        IMapInformation info = mapHost.MapboxMap.MapInformation;

        float newZoom = Mathf.Clamp(currentZoom + zoomDelta, 3f, 20f);
        if (Mathf.Abs(newZoom - currentZoom) < 0.001f)
            return;

        float newScale = initialScale / Mathf.Pow(2f, newZoom - initialZoom);
        LatitudeLongitude? center = null;

        if (gestureInput.TryGetViewportPoint(screenPosition, out Vector3 viewport) &&
            TryRaycastMapPlane(viewport, out Vector3 hit))
        {
            Transform root = mapHost.UnityContext.MapRoot;
            Vector3 localHit = root.InverseTransformPoint(hit);
            Vector2d startMerc = Conversions.LatitudeLongitudeToWebMercator(info.ConvertPositionToLatLng(localHit));
            Vector2d afterMerc = Conversions.LatitudeLongitudeToWebMercator(
                info.ConvertPositionToLatLngForScale(localHit, newScale));
            Vector2d change = afterMerc - startMerc;
            Vector2d newCenterMerc = info.CenterMercator - change;
            LatitudeLongitude ll = Conversions.WebMercatorToLatLon(newCenterMerc);
            center = new LatitudeLongitude(
                System.Math.Clamp(ll.Latitude, -85.06, 85.06),
                ll.Longitude);
        }

        currentZoom = newZoom;
        mapHost.MapboxMap.ChangeView(center, currentZoom, info.Pitch, info.Bearing, newScale);
        PlaceMapCamera();
        RefreshAllPinPositions();
        UpdatePlayerMarkerFromGps();
    }

    public bool TryRaycastMapPlane(Vector3 viewportPoint, out Vector3 worldHit)
    {
        worldHit = Vector3.zero;
        if (mapCamera == null || mapHost == null)
            return false;

        Ray ray = mapCamera.ViewportPointToRay(viewportPoint);
        Plane plane = new Plane(mapHost.transform.up, mapHost.transform.position);
        if (!plane.Raycast(ray, out float enter))
            return false;

        worldHit = ray.GetPoint(enter);
        return true;
    }

    public void TrySelectPinAtScreenPoint(Vector2 screenPosition)
    {
        if (!IsMapReady || mapCamera == null || gestureInput == null)
            return;

        if (!gestureInput.TryGetViewportPoint(screenPosition, out Vector3 viewport))
            return;

        Ray ray = mapCamera.ViewportPointToRay(viewport);
        if (!Physics.Raycast(ray, out RaycastHit hit, 5000f))
            return;

        QuestWorldPin pin = hit.collider.GetComponentInParent<QuestWorldPin>();
        if (pin == null || pin.Quest == null || arPopup == null)
            return;

        float lat = GPSManager.Instance != null ? GPSManager.Instance.CurrentLatitude : 0f;
        float lng = GPSManager.Instance != null ? GPSManager.Instance.CurrentLongitude : 0f;
        SoundManager.Play(SoundId.PinTap);
        arPopup.ShowQuest(pin.Quest, lat, lng);
    }

    IEnumerator BuildMapCoroutine(float latitude, float longitude)
    {
        initializing = true;
        TryAutoBind();

        if (defaultTileMaterial == null)
        {
            Debug.LogError("[QuestMap] Missing default tile material. Assign ElevatedTerrainMaterial on QuestMapController.");
            initializing = false;
            yield break;
        }

        if (mapRawImage == null)
        {
            Debug.LogError("[QuestMap] Missing map RawImage reference.");
            initializing = false;
            yield break;
        }

        currentZoom = initialZoom;
        initialScale = 1f;

        // MapRoot must stay at world origin or Mapbox tile cover breaks.
        mapRoot = new GameObject("QuestMapboxRoot");
        DontDestroyOnLoad(mapRoot);
        mapRoot.transform.position = Vector3.zero;

        int mapLayer = GetOrCreateMapLayer();
        mapRoot.layer = mapLayer;

        GameObject camGo = new GameObject("QuestMapCamera");
        camGo.transform.SetParent(mapRoot.transform, false);
        camGo.layer = mapLayer;
        mapCamera = camGo.AddComponent<Camera>();
        mapCamera.orthographic = false;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color(0.85f, 0.9f, 0.92f, 1f);
        mapCamera.nearClipPlane = 0.3f;
        mapCamera.farClipPlane = 5000f;
        mapCamera.fieldOfView = 60f;
        mapCamera.depth = -20f;
        mapCamera.cullingMask = 1 << mapLayer;
        mapCamera.enabled = true;

        EnsureMapLight(mapRoot.transform, mapLayer);

        mapHost = mapRoot.AddComponent<QuestMapboxHost>();
        mapRoot.AddComponent<StaticApiLayerModuleScript>();
        mapHost.Configure(defaultTileMaterial, latitude, longitude, initialZoom, mapCamera, pitch: 90f, scale: initialScale);

        SyncRenderTextureToRawImage();
        mapCamera.targetTexture = renderTexture;
        mapRawImage.texture = renderTexture;
        mapRawImage.color = Color.white;

        PlaceMapCamera();

        bool ready = false;
        mapHost.Initialized += _ =>
        {
            ready = true;
            IsMapReady = true;
            mapHost.MapboxMap.MapInformation.ViewChanged += OnMapViewChanged;
            PlaceMapCamera();
            EnsurePlayerMarker();
            markersRoot = new GameObject("QuestMarkers").transform;
            markersRoot.SetParent(mapHost.UnityContext.MapRoot, false);
            SetLayerRecursive(markersRoot.gameObject, mapLayer);
            UpdatePlayerMarker(latitude, longitude);

            if (QuestManager.Instance != null)
                SpawnQuestPins(QuestManager.Instance.Quests);
        };

        yield return mapHost.StartCoroutine(mapHost.Initialize());

        float timeout = 30f;
        while (!ready && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        if (!ready)
            Debug.LogError("[QuestMap] Mapbox map initialization timed out.");

        ExcludeMapLayerFromOtherCameras(mapLayer);

        if (mapRoot != null)
            mapRoot.SetActive(IsVisible);
        if (mapCamera != null)
            mapCamera.enabled = IsVisible;

        initializing = false;
    }

    const string MapLayerName = "QuestMap";

    static int GetOrCreateMapLayer()
    {
        int layer = LayerMask.NameToLayer(MapLayerName);
        if (layer >= 0)
            return layer;

        Debug.LogWarning("[QuestMap] Add a layer named 'QuestMap' in Tags & Layers so the AR camera can hide map tiles.");
        return 0;
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        Transform t = go.transform;
        for (int i = 0; i < t.childCount; i++)
            SetLayerRecursive(t.GetChild(i).gameObject, layer);
    }

    static void EnsureMapLight(Transform parent, int layer)
    {
        var lightGo = new GameObject("QuestMapLight");
        lightGo.transform.SetParent(parent, false);
        lightGo.layer = layer;
        lightGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.color = Color.white;
        light.cullingMask = 1 << layer;
    }

    void ExcludeMapLayerFromOtherCameras(int mapLayer)
    {
        if (mapLayer == 0)
            return;

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            if (cam == null || cam == mapCamera)
                continue;
            cam.cullingMask &= ~(1 << mapLayer);
        }
    }

    void SyncRenderTextureToRawImage()
    {
        int w = renderTextureSize;
        int h = renderTextureSize;

        if (mapRawImage != null)
        {
            RectTransform rect = mapRawImage.rectTransform;
            float rw = Mathf.Max(8f, rect.rect.width);
            float rh = Mathf.Max(8f, rect.rect.height);
            float aspect = rw / rh;
            if (aspect >= 1f)
            {
                w = renderTextureSize;
                h = Mathf.Max(8, Mathf.RoundToInt(renderTextureSize / aspect));
            }
            else
            {
                h = renderTextureSize;
                w = Mathf.Max(8, Mathf.RoundToInt(renderTextureSize * aspect));
            }
        }

        if (renderTexture != null)
        {
            if (mapCamera != null)
                mapCamera.targetTexture = null;
            renderTexture.Release();
            Destroy(renderTexture);
        }

        renderTexture = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32);
        renderTexture.name = "QuestMapRT";
        renderTexture.Create();
    }

    void OnMapViewChanged(IMapInformation _)
    {
        RefreshAllPinPositions();
        UpdatePlayerMarkerFromGps();
        PlaceMapCamera();
    }

    void Recenter(float latitude, float longitude, bool animateZoom)
    {
        if (mapHost == null || mapHost.MapboxMap == null)
            return;

        if (mapHost.MapboxMap.Status < InitializationStatus.ReadyForUpdates &&
            mapHost.MapboxMap.Status != InitializationStatus.Initialized &&
            mapHost.MapboxMap.Status != InitializationStatus.LoadingView)
            return;

        var coord = new LatitudeLongitude(latitude, longitude);
        IMapInformation info = mapHost.MapboxMap.MapInformation;
        mapHost.MapboxMap.ChangeView(coord, currentZoom, info.Pitch, info.Bearing, info.Scale);
        PlaceMapCamera();
        RefreshAllPinPositions();
    }

    void PlaceMapCamera()
    {
        if (mapCamera == null || mapHost == null)
            return;

        float scale = mapHost.MapboxMap != null ? mapHost.MapboxMap.MapInformation.Scale : initialScale;
        float distance = cameraDistance * (scale / Mathf.Max(0.0001f, initialScale));
        mapCamera.transform.position = mapHost.transform.position + Vector3.up * distance;
        mapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    void EnsurePlayerMarker()
    {
        if (playerMarker != null || mapHost == null)
            return;

        if (playerMarkerPrefab == null)
        {
            Debug.LogWarning("[QuestMap] Assign playerMarkerPrefab in the Inspector.");
            return;
        }

        playerMarker = Instantiate(playerMarkerPrefab, mapHost.UnityContext.MapRoot);
        playerMarker.name = "PlayerLocation";
        playerMarker.SetActive(true);
        playerMarker.transform.localScale = Vector3.one * playerScale;
        SetLayerRecursive(playerMarker, mapRoot != null ? mapRoot.layer : 0);

        Renderer[] renderers = playerMarker.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material mat = renderers[i].material;
            if (mat != null)
                mat.color = playerColour;
        }
    }

    void UpdatePlayerMarkerFromGps()
    {
        if (GPSManager.Instance == null)
            return;
        UpdatePlayerMarker(GPSManager.Instance.CurrentLatitude, GPSManager.Instance.CurrentLongitude);
    }

    void UpdatePlayerMarker(float latitude, float longitude)
    {
        if (playerMarker == null || mapHost == null || mapHost.MapboxMap == null)
            return;

        PlaceAtLatLng(playerMarker.transform, latitude, longitude, yOffset: 1f);
    }

    void RefreshAllPinPositions()
    {
        if (mapHost == null || mapHost.MapboxMap == null)
            return;

        for (int i = 0; i < questPins.Count; i++)
        {
            QuestWorldPin pin = questPins[i];
            if (pin == null || pin.Quest == null)
                continue;

            PlaceAtLatLng(pin.transform, pin.Quest.latitude, pin.Quest.longitude, yOffset: 2f);
        }
    }

    void PlaceAtLatLng(Transform target, float latitude, float longitude, float yOffset)
    {
        var coord = new LatitudeLongitude(latitude, longitude);
        Vector3 local = mapHost.MapboxMap.MapInformation.ConvertLatLngToPosition(coord);
        local.y = yOffset;
        target.SetParent(mapHost.UnityContext.MapRoot, false);
        target.localPosition = local;
        target.localRotation = Quaternion.identity;
    }

    void TeardownMap()
    {
        if (mapHost != null && mapHost.MapboxMap != null && mapHost.MapboxMap.MapInformation != null)
            mapHost.MapboxMap.MapInformation.ViewChanged -= OnMapViewChanged;

        if (mapCamera != null)
            mapCamera.targetTexture = null;

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
            renderTexture = null;
        }

        if (mapRoot != null)
            Destroy(mapRoot);

        IsMapReady = false;
    }
}
