using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SystemAlertPopup : MonoBehaviour
{
    public enum AlertKind
    {
        None,
        NoInternet,
        LocationServicesOff,
        LocationPermissionDenied
    }

    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text waitingText;
    [SerializeField] private Button primaryButton;
    [SerializeField] private TMP_Text primaryButtonLabel;
    [SerializeField] private Button closeAppButton;
    [SerializeField] private TMP_Text closeAppButtonLabel;

    AlertKind currentKind = AlertKind.None;
    UnityAction primaryAction;

    void Awake()
    {
        if (root == null)
            root = gameObject;

        if (closeAppButton != null)
        {
            closeAppButton.onClick.RemoveListener(CloseApp);
            closeAppButton.onClick.AddListener(CloseApp);
        }

        if (primaryButton != null)
        {
            primaryButton.onClick.RemoveListener(OnPrimaryClicked);
            primaryButton.onClick.AddListener(OnPrimaryClicked);
        }

        Hide();
    }

    public bool IsVisible => root != null && root.activeSelf;
    public AlertKind CurrentKind => currentKind;

    public void Show(
        AlertKind kind,
        string title,
        string message,
        string waiting,
        string primaryLabel,
        bool showPrimary,
        UnityAction onPrimary)
    {
        currentKind = kind;
        primaryAction = onPrimary;

        if (titleText != null)
            titleText.text = title;
        if (messageText != null)
            messageText.text = message;

        bool showWaiting = !string.IsNullOrEmpty(waiting);
        if (waitingText != null)
        {
            waitingText.gameObject.SetActive(showWaiting);
            waitingText.text = waiting ?? "";
        }

        if (primaryButton != null)
        {
            primaryButton.gameObject.SetActive(showPrimary);
            if (primaryButtonLabel != null && !string.IsNullOrEmpty(primaryLabel))
                primaryButtonLabel.text = primaryLabel;
        }

        if (closeAppButtonLabel != null)
            closeAppButtonLabel.text = "Close App";

        bool wasHidden = root == null || !root.activeSelf;
        if (root != null)
            root.SetActive(true);

        if (wasHidden)
            SoundManager.Play(SoundId.PopupOpen);

        transform.SetAsLastSibling();
    }

    public void Hide()
    {
        bool wasVisible = root != null && root.activeSelf;
        currentKind = AlertKind.None;
        primaryAction = null;
        if (root != null)
            root.SetActive(false);

        if (wasVisible)
            SoundManager.Play(SoundId.PopupClose);
    }

    void OnPrimaryClicked()
    {
        SoundManager.Play(SoundId.ButtonPress);
        primaryAction?.Invoke();
    }

    public void CloseApp()
    {
        SoundManager.Play(SoundId.ButtonPress);
        Debug.Log("[SystemAlert] Close App requested.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
