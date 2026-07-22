using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

public class UI_Manager : MonoBehaviour
{
    [Header("Top Level Panels")]
    public GameObject homeScreen;
    public GameObject mainMenu;

    [Header("Main Menu Sub-Tabs")]
    public GameObject homeArea;
    public GameObject mapArea;
    public GameObject profileArea;

    [Header("GPS System Connection")]
    public GPSManager gpsManager;

    [Header("Buttons")]
    public TabButtonGroup tabButtonGroup;
    public Button startQuestButton;
    public Button homeButton;
    public Button mapsButton;
    public Button profileButton;

    [Header("AR System Elements")]
    public GameObject mainCamera;
    public GameObject xrOrigin;
    public GameObject arUiCanvas;
    public GameObject arSession;

    public GameObject GameCanvas;

    private void Start()
    {
        EnsureArSessionReference();

        if (FindFirstObjectByType<FirebaseAuthUI>() == null)
        {
            homeScreen.SetActive(true);
            mainMenu.SetActive(false);
        }
    }

    public void ShowLockedForAuth()
    {
        if (homeScreen != null) homeScreen.SetActive(false);
        if (mainMenu != null) mainMenu.SetActive(false);
    }

    public void ShowHomeAfterAuth()
    {
        if (GameCanvas != null) GameCanvas.SetActive(true);
        if (homeScreen != null) homeScreen.SetActive(true);
        if (mainMenu != null) mainMenu.SetActive(false);
    }

    public void ShowLoggedOutState()
    {
        if (IsArActive())
            ShutdownArSystems();

        if (GameCanvas != null) GameCanvas.SetActive(true);
        if (homeScreen != null) homeScreen.SetActive(false);
        if (mainMenu != null) mainMenu.SetActive(false);

        if (homeArea != null) homeArea.SetActive(false);
        if (mapArea != null) mapArea.SetActive(false);
        if (profileArea != null) profileArea.SetActive(false);

        MapPinManager pins = FindFirstObjectByType<MapPinManager>();
        if (pins != null)
            pins.ClearOldPins();
    }

    private void OnEnable()
    {
        startQuestButton.onClick.RemoveAllListeners();
        startQuestButton.onClick.AddListener(ClickStartQuest);
        homeButton.onClick.RemoveAllListeners();
        homeButton.onClick.AddListener(OpenHomeTab);
        mapsButton.onClick.RemoveAllListeners();
        mapsButton.onClick.AddListener(OpenMapsTab);
        profileButton.onClick.RemoveAllListeners();
        profileButton.onClick.AddListener(OpenProfileTab);
    }

    public void ClickStartQuest()
    {
        SoundManager.Play(SoundId.ButtonPress);
        homeScreen.SetActive(false);
        mainMenu.SetActive(true);
        OpenHomeTabSilent();
    }

    void OpenHomeTabSilent()
    {
        tabButtonGroup.SelectButton(0);
        homeArea.SetActive(true);
        mapArea.SetActive(false);
        if (profileArea != null) profileArea.SetActive(false);

        if (QuestMapController.Instance != null)
            QuestMapController.Instance.Hide();

        HomeDiscoverUI homeUi = homeArea != null ? homeArea.GetComponent<HomeDiscoverUI>() : null;
        if (homeUi != null)
            homeUi.RefreshList();
    }

    public void OpenHomeTab()
    {
        SoundManager.Play(SoundId.TabSwitch);
        tabButtonGroup.SelectButton(0);
        homeArea.SetActive(true);
        mapArea.SetActive(false);
        if (profileArea != null) profileArea.SetActive(false);

        if (QuestMapController.Instance != null)
            QuestMapController.Instance.Hide();

        HomeDiscoverUI homeUi = homeArea != null ? homeArea.GetComponent<HomeDiscoverUI>() : null;
        if (homeUi != null)
            homeUi.RefreshList();
    }

    public void OpenMapsTab()
    {
        SoundManager.Play(SoundId.TabSwitch);
        tabButtonGroup.SelectButton(1);
        homeArea.SetActive(false);
        mapArea.SetActive(true);
        if (profileArea != null) profileArea.SetActive(false);

        if (gpsManager != null)
            gpsManager.StartGPSAllocation();
    }

    public void OpenProfileTab()
    {
        SoundManager.Play(SoundId.TabSwitch);
        tabButtonGroup.SelectButton(2);
        homeArea.SetActive(false);
        mapArea.SetActive(false);
        if (profileArea != null) profileArea.SetActive(true);

        if (QuestMapController.Instance != null)
            QuestMapController.Instance.Hide();

        ProfileUI profileUi = profileArea != null ? profileArea.GetComponent<ProfileUI>() : null;
        if (profileUi != null)
            profileUi.Refresh();
    }

    public void SwitchToARMode()
    {
        if (mainMenu != null) mainMenu.SetActive(false);
        if (homeScreen != null) homeScreen.SetActive(false);
        if (GameCanvas != null) GameCanvas.SetActive(false);
        if (mainCamera != null) mainCamera.SetActive(false);

        EnsureArSessionReference();

        // Start the AR Session before enabling the XR Origin and plane managers.
        if (arSession != null)
            arSession.SetActive(true);

        if (arUiCanvas != null)
            arUiCanvas.SetActive(true);

        if (xrOrigin != null)
        {
            ARPhotoSessionController session = ARPhotoSessionController.EnsureOn(xrOrigin);
            bool wasAlreadyActive = xrOrigin.activeSelf;
            xrOrigin.SetActive(true);

            if (wasAlreadyActive && session != null)
            {
                session.BeginSession();
                session.RefreshArUi();
            }
        }

        Debug.Log("AR Engine Successfully Loaded!");
    }

    public void ExitArToMap()
    {
        ShutdownArSystems();

        if (mainCamera != null) mainCamera.SetActive(true);
        if (GameCanvas != null) GameCanvas.SetActive(true);
        if (homeScreen != null) homeScreen.SetActive(false);
        if (mainMenu != null) mainMenu.SetActive(true);

        OpenMapsTab();
        Debug.Log("Returned from AR to Map.");
    }

    public void ExitArWithoutPhoto()
    {
        ShutdownArSystems();

        if (mainCamera != null) mainCamera.SetActive(true);
        if (GameCanvas != null) GameCanvas.SetActive(true);
        if (homeScreen != null) homeScreen.SetActive(false);
        if (mainMenu != null) mainMenu.SetActive(true);

        if (QuestManager.Instance != null)
            QuestManager.Instance.SelectQuest(null);

        OpenHomeTab();
        Debug.Log("Exited AR without photo — returned to Home.");
    }

    void ShutdownArSystems()
    {
        if (arUiCanvas != null) arUiCanvas.SetActive(false);
        if (xrOrigin != null) xrOrigin.SetActive(false);
        if (arSession != null) arSession.SetActive(false);
    }

    bool IsArActive()
    {
        return (arUiCanvas != null && arUiCanvas.activeSelf)
            || (xrOrigin != null && xrOrigin.activeSelf)
            || (arSession != null && arSession.activeSelf);
    }

    void EnsureArSessionReference()
    {
        if (arSession != null)
            return;

        ARSession session = FindFirstObjectByType<ARSession>(FindObjectsInactive.Include);
        if (session != null)
            arSession = session.gameObject;
        else
            Debug.LogError("[UI] AR Session object missing from the scene.");
    }
}
