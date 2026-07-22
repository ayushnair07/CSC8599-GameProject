using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ARPhotoUIView : MonoBehaviour
{
    [Header("Coaching")]
    [SerializeField] GameObject coachPanel;
    [SerializeField] TMP_Text coachText;

    [Header("Actions")]
    [SerializeField] Button exitButton;
    [SerializeField] Button captureButton;

    [Header("Model Selector")]
    [SerializeField] GameObject modelStripRoot;
    [SerializeField] Transform modelButtonContainer;
    [SerializeField] ARPhotoModelButton modelButtonTemplate;

    public event Action ExitClicked;

    public Button CaptureButton => captureButton;
    public Transform ModelButtonContainer => modelButtonContainer;
    public ARPhotoModelButton ModelButtonTemplate => modelButtonTemplate;

    void Awake()
    {
        if (modelButtonTemplate != null)
            modelButtonTemplate.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        if (exitButton == null)
            return;

        exitButton.onClick.RemoveListener(RaiseExit);
        exitButton.onClick.AddListener(RaiseExit);
    }

    void OnDisable()
    {
        if (exitButton != null)
            exitButton.onClick.RemoveListener(RaiseExit);
    }

    void RaiseExit() => ExitClicked?.Invoke();

    public void SetCoachText(string message)
    {
        if (coachText != null)
            coachText.text = message ?? string.Empty;
    }

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }

    public void ShowAll()
    {
        gameObject.SetActive(true);
        if (coachPanel != null) coachPanel.SetActive(true);
        if (exitButton != null) exitButton.gameObject.SetActive(true);
        if (captureButton != null) captureButton.gameObject.SetActive(true);
        if (modelStripRoot != null) modelStripRoot.SetActive(true);
    }
}
