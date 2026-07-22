#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Batch: -executeMethod MapUiPrefabsSetup.SetupBatch
/// </summary>
public static class MapUiPrefabsSetup
{
    const string ScenePath = "Assets/Scenes/AR_Quest.unity";
    const string PrefabRoot = "Assets/_Project/Prefabs";
    const string UiPrefabRoot = "Assets/_Project/UI";
    const string RecenterPath = UiPrefabRoot + "/RecenterMapButton.prefab";
    const string ToastPath = UiPrefabRoot + "/QuestToast.prefab";
    const string UiPinPath = PrefabRoot + "/Pin Prefab.prefab";
    const string WorldPinPath = PrefabRoot + "/QuestWorldPin.prefab";
    const string PlayerMarkerPath = PrefabRoot + "/PlayerMapMarker.prefab";
    public static void SetupMenu()
    {
        if (SetupInternal())
        {
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Map Prefabs", "Recenter, toast, and map pin prefabs created and wired.", "OK");
        }
    }

    public static void SetupBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        bool ok = SetupInternal();
        if (ok)
        {
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[MapUiPrefabsSetup] Map prefabs created and wired.");
        }

        EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool SetupInternal()
    {
        Directory.CreateDirectory(PrefabRoot);
        Directory.CreateDirectory(UiPrefabRoot);

        GameObject recenterPrefab = EnsureRecenterPrefab();
        QuestToastView toastPrefab = EnsureToastPrefab();
        GameObject uiPin = EnsureUiPinPrefab();
        QuestWorldPin worldPin = EnsureWorldPinPrefab();
        GameObject playerMarker = EnsurePlayerMarkerPrefab();

        // Place recenter under Map Area
        GameObject mapArea = GameObject.Find("Map Area") ?? FindInactiveByName("Map Area");
        Button recenterBtn = null;
        if (mapArea != null)
        {
            Transform existing = mapArea.transform.Find("RecenterMapButton");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(recenterPrefab, mapArea.transform);
            instance.name = "RecenterMapButton";
            instance.SetActive(false);
            recenterBtn = instance.GetComponent<Button>();
        }

        // Place toast under GameCanvas
        QuestToastView toast = Object.FindFirstObjectByType<QuestToastView>(FindObjectsInactive.Include);
        if (toast == null)
        {
            UI_Manager ui = Object.FindFirstObjectByType<UI_Manager>(FindObjectsInactive.Include);
            Transform parent = ui != null && ui.GameCanvas != null ? ui.GameCanvas.transform : null;
            if (parent == null)
            {
                Canvas c = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
                parent = c != null ? c.transform : null;
            }

            if (parent != null)
            {
                GameObject toastGo = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab.gameObject, parent);
                toastGo.name = "QuestToast";
                toast = toastGo.GetComponent<QuestToastView>();
                toast.Hide();
            }
        }

        QuestMapController map = Object.FindFirstObjectByType<QuestMapController>(FindObjectsInactive.Include);
        if (map == null)
        {
            GameObject mapGo = new GameObject("QuestMapController");
            map = mapGo.AddComponent<QuestMapController>();
        }

        SerializedObject so = new SerializedObject(map);
        if (recenterBtn != null)
            so.FindProperty("recenterButton").objectReferenceValue = recenterBtn;
        so.FindProperty("questPinPrefab").objectReferenceValue = worldPin;
        so.FindProperty("playerMarkerPrefab").objectReferenceValue = playerMarker;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(map);

        // Keep GPSManager pointing at the scene controller.
        GPSManager gps = Object.FindFirstObjectByType<GPSManager>(FindObjectsInactive.Include);
        if (gps != null)
        {
            SerializedObject gpsSo = new SerializedObject(gps);
            SerializedProperty questMapProp = gpsSo.FindProperty("questMap");
            if (questMapProp != null)
            {
                questMapProp.objectReferenceValue = map;
                gpsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gps);
            }
        }

        QuestManager qm = Object.FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include);
        if (qm != null && toast != null)
        {
            SerializedObject qmSo = new SerializedObject(qm);
            qmSo.FindProperty("toastView").objectReferenceValue = toast;
            qmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(qm);
        }

        MapPinManager pins = Object.FindFirstObjectByType<MapPinManager>(FindObjectsInactive.Include);
        if (pins != null)
        {
            SerializedObject pinSo = new SerializedObject(pins);
            pinSo.FindProperty("pinPrefab").objectReferenceValue = uiPin;
            pinSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pins);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return true;
    }

    static GameObject FindInactiveByName(string name)
    {
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == name && all[i].gameObject.scene.IsValid())
                return all[i].gameObject;
        }

        return null;
    }

    static GameObject EnsureRecenterPrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(RecenterPath);
        if (existing != null)
            return existing;

        var go = new GameObject("RecenterMapButton", typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-24f, 24f);
        rt.sizeDelta = new Vector2(140f, 44f);
        go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.92f);

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
        var label = labelGo.AddComponent<TextMeshProUGUI>();
        label.text = "My location";
        label.fontSize = 16;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.1f, 0.1f, 0.1f, 1f);
        label.raycastTarget = false;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, RecenterPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static QuestToastView EnsureToastPrefab()
    {
        QuestToastView existing = AssetDatabase.LoadAssetAtPath<QuestToastView>(ToastPath);
        if (existing != null)
            return existing;

        var go = new GameObject("QuestToast", typeof(RectTransform), typeof(Image), typeof(QuestToastView));
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.1f, 0.78f);
        rt.anchorMax = new Vector2(0.9f, 0.94f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(16f, 8f);
        textRt.offsetMax = new Vector2(-16f, -8f);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 28f;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.text = "Toast message";

        QuestToastView view = go.GetComponent<QuestToastView>();
        SerializedObject so = new SerializedObject(view);
        so.FindProperty("root").objectReferenceValue = go;
        so.FindProperty("messageText").objectReferenceValue = tmp;
        so.FindProperty("background").objectReferenceValue = go.GetComponent<Image>();
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, ToastPath);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<QuestToastView>();
    }

    static GameObject EnsureUiPinPrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(UiPinPath);
        if (existing != null)
        {
            // Ensure components exist on the prefab asset.
            string path = UiPinPath;
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            if (contents.GetComponent<Image>() == null) contents.AddComponent<Image>();
            if (contents.GetComponent<Button>() == null) contents.AddComponent<Button>();
            if (contents.GetComponent<QuestPinView>() == null) contents.AddComponent<QuestPinView>();
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        var go = new GameObject("Pin Prefab", typeof(RectTransform), typeof(Image), typeof(Button), typeof(QuestPinView));
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);
        go.GetComponent<Image>().color = Color.black;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, UiPinPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static QuestWorldPin EnsureWorldPinPrefab()
    {
        QuestWorldPin existing = AssetDatabase.LoadAssetAtPath<QuestWorldPin>(WorldPinPath);
        if (existing != null)
            return existing;

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "QuestWorldPin";
        Object.DestroyImmediate(sphere.GetComponent<SphereCollider>());
        var col = sphere.AddComponent<SphereCollider>();
        col.radius = 0.6f;
        sphere.AddComponent<QuestWorldPin>();

        Renderer r = sphere.GetComponent<Renderer>();
        if (r != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            r.sharedMaterial = new Material(shader) { color = Color.black };
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(sphere, WorldPinPath);
        Object.DestroyImmediate(sphere);
        return prefab.GetComponent<QuestWorldPin>();
    }

    static GameObject EnsurePlayerMarkerPrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerMarkerPath);
        if (existing != null)
            return existing;

        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        root.name = "PlayerMapMarker";
        Object.DestroyImmediate(root.GetComponent<Collider>());

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "PlayerRing";
        ring.transform.SetParent(root.transform, false);
        ring.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        ring.transform.localScale = new Vector3(2.2f, 0.05f, 2.2f);
        Object.DestroyImmediate(ring.GetComponent<Collider>());

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Renderer rootR = root.GetComponent<Renderer>();
        if (rootR != null)
            rootR.sharedMaterial = new Material(shader) { color = new Color(0.15f, 0.45f, 1f, 1f) };
        Renderer ringR = ring.GetComponent<Renderer>();
        if (ringR != null)
            ringR.sharedMaterial = new Material(shader) { color = new Color(0.15f, 0.45f, 1f, 0.35f) };

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerMarkerPath);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
#endif
