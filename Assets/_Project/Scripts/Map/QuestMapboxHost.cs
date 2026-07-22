using Mapbox.BaseModule.Data.DataFetchers;
using Mapbox.BaseModule.Data.Platform.Cache;
using Mapbox.BaseModule.Map;
using Mapbox.BaseModule.Unity;
using Mapbox.BaseModule.Utilities;
using Mapbox.Example.Scripts.Map;
using Mapbox.Example.Scripts.ModuleBehaviours;
using Mapbox.UnityMapService;
using Mapbox.UnityMapService.TileProviders;
using UnityEngine;

public class QuestMapboxHost : MapboxMapBehaviour
{
    Camera mapCamera;

    public void Configure(
        Material defaultTileMaterial,
        double latitude,
        double longitude,
        float zoom,
        Camera camera,
        float pitch = 90f,
        float scale = 1f)
    {
        _defaultTileMaterial = defaultTileMaterial;
        mapCamera = camera;
        InitializeOnStart = false;
        LocationFactory = null;

        MapInformation = new MapInformation(
            $"{latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)},{longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
            pitch,
            scale,
            zoom);

        if (UnityContext == null)
            UnityContext = new UnityContext();

        UnityContext.MapRoot = transform;
        UnityContext.CoroutineStarter = this;

        if (UnityContext.BaseTileRoot == null)
        {
            var tileRootGo = new GameObject("BaseTiles");
            tileRootGo.transform.SetParent(transform, false);
            tileRootGo.layer = gameObject.layer;
            UnityContext.BaseTileRoot = tileRootGo.transform;
        }
        else
        {
            UnityContext.BaseTileRoot.gameObject.layer = gameObject.layer;
        }
    }

    public void SetMapCamera(Camera camera)
    {
        mapCamera = camera;
    }

    protected override MapService GetMapService(MapboxContext mapboxContext, UnityContext unityContext)
    {
        Camera cam = mapCamera != null ? mapCamera : Camera.main;
        if (cam == null)
            Debug.LogError("[QuestMap] No map camera for tile provider — map tiles will not load.");

        var tileProvider = TileProvider != null
            ? TileProvider.Core
            : new UnityTileProvider(new UnityTileProviderSettings(cam));

        var dataFetchingManager = CreateDataFetchingManager(mapboxContext);
        var cacheManager = GetCacheManager(unityContext, dataFetchingManager);

        return new MapUnityService(
            unityContext,
            mapboxContext,
            tileProvider,
            cacheManager,
            dataFetchingManager);
    }
}
