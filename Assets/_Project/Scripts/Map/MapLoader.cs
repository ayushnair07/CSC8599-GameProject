using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;

public class MapLoader : MonoBehaviour
{
    [Header("UI Reference")]
    public RawImage mapRawImage;

    [Header("Mapbox Settings")]
    public string mapboxAccessToken = "YOUR_MAPBOX_TOKEN_HERE";
    public string mapStyle = "mapbox/streets-v12";
    [HideInInspector] public float renderScale = 1f;
    public int zoomLevel = 14;
    private int dynamicWidth;
    private int dynamicHeight;

    public void LoadMap(float latitude, float longitude)
    {
        CalculateDynamicDimensions();
        StartCoroutine(FetchMapboxTexture(latitude, longitude));
    }

    private void CalculateDynamicDimensions()
    {
        RectTransform rect = mapRawImage.GetComponent<RectTransform>();
        Vector2 uiSize = rect.rect.size;
        float aspectRatio = uiSize.x / uiSize.y;

        float targetWidth = uiSize.x;
        float targetHeight = uiSize.y;

        if (targetWidth > 1280 || targetHeight > 1280)
        {
            if (targetWidth > targetHeight)
            {
                targetWidth = 1280;
                targetHeight = 1280 / aspectRatio;
            }
            else
            {
                targetHeight = 1280;
                targetWidth = 1280 * aspectRatio;
            }
        }

        dynamicWidth = Mathf.RoundToInt(targetWidth);
        dynamicHeight = Mathf.RoundToInt(targetHeight);
        renderScale = uiSize.x / dynamicWidth;
    }

    private IEnumerator FetchMapboxTexture(float lat, float lng)
    {
        string url = $"https://api.mapbox.com/styles/v1/{mapStyle}/static/" +
                             $"{lng},{lat},{zoomLevel},0/" +
                             $"{dynamicWidth}x{dynamicHeight}" +
                             $"?access_token={mapboxAccessToken}";

        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError("Mapbox Download Error: " + request.error);
            }
            else
            {
                Texture2D mapTexture = DownloadHandlerTexture.GetContent(request);
                mapRawImage.texture = mapTexture;
            }
        }
    }
}
