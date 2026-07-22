using UnityEngine;

public static class FrameRateBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyTargetFrameRate()
    {
        QualitySettings.vSyncCount = 0;

        int refresh = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        int target = refresh > 0 ? refresh : 60;

        Application.targetFrameRate = target;
        Debug.Log($"[FrameRate] targetFrameRate set to {target} (device display {refresh}Hz).");
    }
}
