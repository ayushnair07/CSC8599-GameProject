using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MapPinManager : MonoBehaviour
{
    [Header("UI References")]
    public RectTransform mapRect;
    public GameObject pinPrefab;
    public ARPopupController arPopup;

    [Header("Map Settings")]
    public int zoomLevel = 14;
    public MapLoader mapLoader;

    [Header("Pin Colours")]
    public Color availableColour = Color.black;
    public Color completedColour = new Color(0.15f, 0.7f, 0.25f, 1f);

    readonly List<QuestPinView> pins = new List<QuestPinView>();
    readonly HashSet<string> enteredRadiusNotified = new HashSet<string>();

    float mapCenterLat;
    float mapCenterLng;

    private void OnEnable()
    {
        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged += RefreshPinStates;
    }

    private void Start()
    {
        if (QuestProgressService.Instance != null)
        {
            QuestProgressService.Instance.OnProgressChanged -= RefreshPinStates;
            QuestProgressService.Instance.OnProgressChanged += RefreshPinStates;
        }
    }

    private void OnDisable()
    {
        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged -= RefreshPinStates;
    }

    public void ClearOldPins()
    {
        pins.Clear();

        if (QuestMapController.Instance != null)
            QuestMapController.Instance.ClearQuestPins();

        if (mapRect == null)
            return;

        for (int i = mapRect.childCount - 1; i >= 0; i--)
        {
            Transform child = mapRect.GetChild(i);
            if (child.GetComponent<QuestPinView>() != null || child.CompareTag("UI_Pin"))
                Destroy(child.gameObject);
        }
    }

    public void SpawnAllQuestPins(float playerLat, float playerLng, IReadOnlyList<QuestDefinition> quests)
    {
        if (QuestMapController.Instance != null)
        {
            mapCenterLat = playerLat;
            mapCenterLng = playerLng;
            ClearOldPins();
            if (QuestMapController.Instance.IsMapReady)
                QuestMapController.Instance.SpawnQuestPins(quests);
            return;
        }

        mapCenterLat = playerLat;
        mapCenterLng = playerLng;
        ClearOldPins();

        if (quests == null || pinPrefab == null || mapRect == null)
            return;

        for (int i = 0; i < quests.Count; i++)
        {
            QuestDefinition quest = quests[i];
            if (quest == null || string.IsNullOrEmpty(quest.id))
                continue;

            SpawnPin(quest);
        }

        RefreshPinStates();
        UpdateProximity(playerLat, playerLng);
    }

    void SpawnPin(QuestDefinition quest)
    {
        if (pinPrefab == null)
        {
            Debug.LogWarning("[MapPinManager] Assign a Pin Prefab with QuestPinView + Button.");
            return;
        }

        Vector2 centerPixel = LatLonToPixels(mapCenterLat, mapCenterLng, zoomLevel);
        Vector2 pinPixel = LatLonToPixels(quest.latitude, quest.longitude, zoomLevel);
        Vector2 offset = pinPixel - centerPixel;
        offset.y = -offset.y;

        float scaleFactor = mapLoader != null ? mapLoader.renderScale : 1f;

        GameObject newPin = Instantiate(pinPrefab, mapRect);
        newPin.name = "Pin_" + quest.id;
        if (!newPin.CompareTag("UI_Pin"))
        {
            try { newPin.tag = "UI_Pin"; } catch { /* tag may not exist */ }
        }

        RectTransform pinRect = newPin.GetComponent<RectTransform>();
        if (pinRect != null)
        {
            pinRect.anchoredPosition = offset * scaleFactor;
            pinRect.sizeDelta = new Vector2(36f, 36f);
        }

        QuestPinView view = newPin.GetComponent<QuestPinView>();
        if (view == null)
        {
            Debug.LogError("[MapPinManager] Pin Prefab is missing QuestPinView.");
            Destroy(newPin);
            return;
        }

        view.Bind(quest, availableColour, completedColour);

        Button button = newPin.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogError("[MapPinManager] Pin Prefab is missing Button.");
            Destroy(newPin);
            return;
        }

        button.onClick.RemoveAllListeners();
        QuestDefinition captured = quest;
        button.onClick.AddListener(() => OnPinClicked(captured));

        pins.Add(view);
    }

    public void UpdateProximity(float playerLat, float playerLng)
    {
        QuestManager quests = QuestManager.Instance;
        if (quests == null)
            return;

        IReadOnlyList<QuestDefinition> all = quests.Quests;
        if (all != null)
        {
            for (int i = 0; i < all.Count; i++)
            {
                QuestDefinition quest = all[i];
                if (quest == null || string.IsNullOrEmpty(quest.id))
                    continue;

                bool inside = quests.IsWithinRadius(quest, playerLat, playerLng);
                if (inside && enteredRadiusNotified.Add(quest.id))
                    quests.NotifyEnteredRadius(quest);
            }
        }
        else
        {
            for (int i = 0; i < pins.Count; i++)
            {
                QuestPinView pin = pins[i];
                if (pin == null || pin.Quest == null)
                    continue;

                bool inside = quests.IsWithinRadius(pin.Quest, playerLat, playerLng);
                if (inside && enteredRadiusNotified.Add(pin.Quest.id))
                    quests.NotifyEnteredRadius(pin.Quest);
            }
        }

        if (arPopup != null && arPopup.IsOpen)
            arPopup.RefreshDistanceAndAvailability(playerLat, playerLng);
    }

    public void RefreshPinStates()
    {
        if (QuestMapController.Instance != null)
            QuestMapController.Instance.RefreshPinVisuals();

        for (int i = 0; i < pins.Count; i++)
        {
            if (pins[i] != null)
                pins[i].RefreshVisual();
        }
    }

    void OnPinClicked(QuestDefinition quest)
    {
        if (arPopup == null || quest == null)
            return;

        SoundManager.Play(SoundId.PinTap);

        float lat = 0f;
        float lng = 0f;
        if (GPSManager.Instance != null)
        {
            lat = GPSManager.Instance.CurrentLatitude;
            lng = GPSManager.Instance.CurrentLongitude;
        }

        arPopup.ShowQuest(quest, lat, lng);
    }

    static Vector2 LatLonToPixels(float lat, float lon, int zoom)
    {
        float tileSize = 512f;
        float x = (lon + 180f) / 360f * tileSize * Mathf.Pow(2, zoom);
        float latRad = lat * Mathf.Deg2Rad;
        float y = (1f - Mathf.Log(Mathf.Tan(latRad) + 1f / Mathf.Cos(latRad)) / Mathf.PI) / 2f * tileSize * Mathf.Pow(2, zoom);
        return new Vector2(x, y);
    }
}
