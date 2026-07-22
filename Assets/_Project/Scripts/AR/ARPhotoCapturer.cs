using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ARPhotoCapturer : MonoBehaviour
{
    [SerializeField] GameObject[] uiToHide;

    [Header("Shutter Button")]
    public Button captureButton;

    [Header("After Capture")]
    [SerializeField] private float exitDelaySeconds = 0.15f;
    [SerializeField] private float gallerySaveTimeoutSeconds = 10f;

    bool isCapturing;

    private void Start()
    {
        if (captureButton != null)
        {
            captureButton.onClick.RemoveListener(TakePhoto);
            captureButton.onClick.AddListener(TakePhoto);
        }
    }

    public void TakePhoto()
    {
        if (isCapturing)
            return;

        StartCoroutine(TakeScreenshotAndSave());
    }

    IEnumerator TakeScreenshotAndSave()
    {
        isCapturing = true;
        ARPhotoSessionController session = FindFirstObjectByType<ARPhotoSessionController>();
        if (session != null)
            session.SetSelectorVisible(false);
        RuntimeDebugTools.SetOverlayVisible(false);

        if (uiToHide != null)
        {
            for (int i = 0; i < uiToHide.Length; i++)
            {
                if (uiToHide[i] != null)
                    uiToHide[i].SetActive(false);
            }
        }

        yield return new WaitForEndOfFrame();

        SoundManager.Play(SoundId.PhotoShutter);

        Texture2D ss = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        ss.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        ss.Apply();
        RuntimeDebugTools.SetOverlayVisible(true);

        string fileName = "AR_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";

        bool saveFinished = false;
        bool saveSucceeded = false;
        string savedPath = null;
        NativeGallery.SaveImageToGallery(ss, "MyARPhotos", fileName, (success, path) =>
        {
            saveSucceeded = success;
            savedPath = path;
            saveFinished = true;
        });

        Destroy(ss);

        float deadline = Time.realtimeSinceStartup + gallerySaveTimeoutSeconds;
        while (!saveFinished && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (!saveFinished || !saveSucceeded)
        {
            Debug.LogError(saveFinished
                ? $"[AR Photo] Gallery save failed: {savedPath}"
                : "[AR Photo] Gallery save timed out.");
            if (session != null)
                session.SetSelectorVisible(true);
            RestoreCaptureUi();
            isCapturing = false;
            yield break;
        }

        Debug.Log("[AR Photo] Saved: " + savedPath);
        SoundManager.Play(SoundId.PhotoSaved);

        if (exitDelaySeconds > 0f)
            yield return new WaitForSecondsRealtime(exitDelaySeconds);

        // Quest progress is awarded only after the gallery confirms the save.
        if (session != null)
            session.SetSelectorVisible(true);
        if (QuestManager.Instance != null)
            QuestManager.Instance.CompleteActiveQuestFromPhoto();
        else
            RestoreCaptureUi();

        isCapturing = false;
    }

    void RestoreCaptureUi()
    {
        if (uiToHide == null)
            return;

        for (int i = 0; i < uiToHide.Length; i++)
        {
            if (uiToHide[i] != null)
                uiToHide[i].SetActive(true);
        }
    }
}
