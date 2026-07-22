using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ARPopupController : MonoBehaviour
{
    [Header("Actions")]
    public Button startARButton;
    public Button cancelButton;
    public Button openMapsButton;
    public UI_Manager uiManager;

    [Header("Content")]
    [SerializeField] private Image questImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text whyVisitText;
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private TMP_Text statusText;

    QuestDefinition currentQuest;
    bool withinRadius;

    public bool IsOpen => gameObject.activeSelf;

    void Start()
    {
        WireButtons();
    }

    void OnEnable()
    {
        WireButtons();
    }

    void WireButtons()
    {
        if (startARButton != null)
        {
            startARButton.onClick.RemoveListener(OnStartARClicked);
            startARButton.onClick.AddListener(OnStartARClicked);
        }

        if (cancelButton != null)
        {
            cancelButton.onClick.RemoveListener(OnCancelClicked);
            cancelButton.onClick.AddListener(OnCancelClicked);
        }

        if (openMapsButton != null)
        {
            openMapsButton.onClick.RemoveListener(OnOpenMapsClicked);
            openMapsButton.onClick.AddListener(OnOpenMapsClicked);
        }
    }

    public void ShowQuest(QuestDefinition quest, float playerLat, float playerLng)
    {
        currentQuest = quest;
        if (QuestManager.Instance != null)
            QuestManager.Instance.SelectQuest(quest);

        bool wasClosed = !gameObject.activeSelf;
        gameObject.SetActive(true);
        if (wasClosed)
            SoundManager.Play(SoundId.PopupOpen);

        RefreshContent(playerLat, playerLng);
    }

    public void ShowPopup()
    {
        bool wasClosed = !gameObject.activeSelf;
        gameObject.SetActive(true);
        if (wasClosed)
            SoundManager.Play(SoundId.PopupOpen);
    }

    public void RefreshDistanceAndAvailability(float playerLat, float playerLng)
    {
        if (!IsOpen || currentQuest == null)
            return;

        RefreshContent(playerLat, playerLng);
    }

    void RefreshContent(float playerLat, float playerLng)
    {
        if (currentQuest == null)
            return;

        float distance = QuestManager.Instance != null
            ? QuestManager.Instance.GetDistanceMetres(currentQuest, playerLat, playerLng)
            : GeoUtil.DistanceMetres(playerLat, playerLng, currentQuest.latitude, currentQuest.longitude);

        withinRadius = distance <= currentQuest.triggerRadiusMetres;
        bool completed = QuestManager.Instance != null && QuestManager.Instance.IsCompleted(currentQuest.id);

        if (questImage != null)
        {
            questImage.sprite = currentQuest.refImage;
            questImage.enabled = currentQuest.refImage != null;
            questImage.preserveAspect = true;
        }

        if (titleText != null)
            titleText.text = currentQuest.displayName;

        if (descriptionText != null)
            descriptionText.text = currentQuest.shortDescription;

        if (whyVisitText != null)
            whyVisitText.text = "Why visit?\n" + currentQuest.whyVisit;

        if (distanceText != null)
        {
            distanceText.text = distance < 1000f
                ? $"Distance: {distance:0} m"
                : $"Distance: {distance / 1000f:0.00} km";
        }

        if (statusText != null)
            statusText.text = completed ? "Status: Completed" : "Status: Available";


        if (startARButton != null)
        {
            startARButton.interactable = withinRadius;
            TMP_Text buttonLabel = startARButton.GetComponentInChildren<TMP_Text>();
            if (buttonLabel != null)
                buttonLabel.text = completed ? "Replay AR" : "Start AR";
        }

        if (openMapsButton != null)
            openMapsButton.interactable = true;
    }

    void OnCancelClicked()
    {
        SoundManager.Play(SoundId.PopupClose);
        gameObject.SetActive(false);
        currentQuest = null;
    }

    void OnStartARClicked()
    {
        if (currentQuest == null || !withinRadius)
            return;

        SoundManager.Play(SoundId.ButtonPress);

        if (QuestManager.Instance != null)
            QuestManager.Instance.BeginArForQuest(currentQuest.id);

        SoundManager.Play(SoundId.PopupClose);
        gameObject.SetActive(false);

        if (uiManager != null)
            uiManager.SwitchToARMode();
        else
            Debug.LogError("[ARPopup] UI Manager reference missing.");
    }

    void OnOpenMapsClicked()
    {
        if (currentQuest == null)
            return;

        SoundManager.Play(SoundId.ButtonPress);

        string lat = currentQuest.latitude.ToString(CultureInfo.InvariantCulture);
        string lng = currentQuest.longitude.ToString(CultureInfo.InvariantCulture);
        Application.OpenURL($"https://www.google.com/maps/dir/?api=1&destination={lat},{lng}&travelmode=walking");
    }
}
