#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Batch: -executeMethod HomeAndPopupUISetup.SetupBatch
/// </summary>
public static class HomeAndPopupUISetup
{
    const string ScenePath = "Assets/Scenes/AR_Quest.unity";
    const string PrefabRoot = "Assets/_Project/UI";
    const string CardPrefabPath = PrefabRoot + "/NearbyQuestCard.prefab";
    const string AlertPrefabPath = PrefabRoot + "/SystemAlertPopup.prefab";
    public static void SetupMenu()
    {
        if (SetupInternal())
        {
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("UI Setup", "Home list, quest popup, and system alerts are in the scene/prefabs.", "OK");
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
            Debug.Log("[HomeAndPopupUISetup] Home, quest popup, and system alerts created and wired.");
        }

        EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool SetupInternal()
    {
        Directory.CreateDirectory(PrefabRoot);

        NearbyQuestCardView cardPrefab = EnsureCardPrefab();
        SystemAlertPopup alertPrefab = EnsureAlertPrefab();

        HomeDiscoverUI home = Object.FindFirstObjectByType<HomeDiscoverUI>(FindObjectsInactive.Include);
        if (home == null)
        {
            Debug.LogError("[HomeAndPopupUISetup] HomeDiscoverUI not found.");
            return false;
        }

        SetupHomeArea(home, cardPrefab);

        ARPopupController popup = Object.FindFirstObjectByType<ARPopupController>(FindObjectsInactive.Include);
        if (popup == null)
        {
            Debug.LogError("[HomeAndPopupUISetup] ARPopupController not found.");
            return false;
        }

        SetupQuestPopup(popup);
        SetupSystemMonitor(alertPrefab);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return true;
    }

    static void SetupHomeArea(HomeDiscoverUI home, NearbyQuestCardView cardPrefab)
    {
        Transform root = home.transform;

        // Hide old placeholder labels
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child == root) continue;
            if (child.name == "Nearby Quests(TMP)" || child.name.StartsWith("Text (TMP)"))
                child.gameObject.SetActive(false);
        }

        DestroyNamed(root, "HomeHeaderTitle");
        DestroyNamed(root, "HomeHeaderSubtitle");
        DestroyNamed(root, "NearbyHeader");
        DestroyNamed(root, "NearbyScroll");
        DestroyNamed(root, "HomeBackground");

        RectTransform bg = EnsureImage(root, "HomeBackground", true);
        bg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.96f);
        bg.SetAsFirstSibling();

        EnsureTmp(root, "HomeHeaderTitle", "Welcome to Newcastle", 36, FontStyles.Bold);
        PlaceTop(root.Find("HomeHeaderTitle").GetComponent<RectTransform>(), -36f, 920f, 48f);

        EnsureTmp(root, "HomeHeaderSubtitle", "Explore your new city", 22, FontStyles.Normal);
        PlaceTop(root.Find("HomeHeaderSubtitle").GetComponent<RectTransform>(), -84f, 920f, 36f);

        EnsureTmp(root, "NearbyHeader", "Nearby Quests", 26, FontStyles.Bold);
        PlaceTop(root.Find("NearbyHeader").GetComponent<RectTransform>(), -130f, 920f, 36f);

        Transform content = EnsureScroll(root, "NearbyScroll", new Vector2(24f, 120f), new Vector2(-24f, -170f));

        SerializedObject so = new SerializedObject(home);
        so.FindProperty("listContent").objectReferenceValue = content;
        so.FindProperty("cardPrefab").objectReferenceValue = cardPrefab;
        // keep questPopup if already set
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(home);
    }

    static void SetupQuestPopup(ARPopupController popup)
    {
        Transform root = popup.transform;
        Transform panel = root.Find("BG") ?? root;

        // Dimmer already may exist; ensure content labels
        TMP_Text title = EnsureTmp(panel, "QuestTitle", "Quest Name", 28, FontStyles.Bold);
        PlaceCenter(title.rectTransform, new Vector2(0f, 180f), new Vector2(520f, 40f));

        TMP_Text desc = EnsureTmp(panel, "QuestDescription", "Description", 18, FontStyles.Normal);
        PlaceCenter(desc.rectTransform, new Vector2(0f, 120f), new Vector2(520f, 55f));

        TMP_Text why = EnsureTmp(panel, "QuestWhyVisit", "Why visit?", 16, FontStyles.Normal);
        PlaceCenter(why.rectTransform, new Vector2(0f, 45f), new Vector2(520f, 80f));

        TMP_Text distance = EnsureTmp(panel, "QuestDistance", "Distance", 16, FontStyles.Normal);
        PlaceCenter(distance.rectTransform, new Vector2(0f, -20f), new Vector2(520f, 28f));

        TMP_Text status = EnsureTmp(panel, "QuestStatus", "Status", 16, FontStyles.Bold);
        PlaceCenter(status.rectTransform, new Vector2(0f, -50f), new Vector2(520f, 28f));

        TMP_Text hint = EnsureTmp(panel, "QuestHint", "Hint", 15, FontStyles.Italic);
        PlaceCenter(hint.rectTransform, new Vector2(0f, -85f), new Vector2(520f, 40f));

        Button maps = EnsureButton(panel, "OpenGoogleMapsButton", "Open in Google Maps",
            new Vector2(0f, -125f), new Vector2(320f, 44f), new Color(0.15f, 0.45f, 0.85f, 1f));

        SerializedObject so = new SerializedObject(popup);
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("descriptionText").objectReferenceValue = desc;
        so.FindProperty("whyVisitText").objectReferenceValue = why;
        so.FindProperty("distanceText").objectReferenceValue = distance;
        so.FindProperty("statusText").objectReferenceValue = status;
        so.FindProperty("hintText").objectReferenceValue = hint;
        so.FindProperty("openMapsButton").objectReferenceValue = maps;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(popup);
    }

    static void SetupSystemMonitor(SystemAlertPopup alertPrefabSource)
    {
        SystemStatusMonitor monitor = Object.FindFirstObjectByType<SystemStatusMonitor>(FindObjectsInactive.Include);
        if (monitor == null)
        {
            // Dedicated overlay canvas so alerts sit above all UI and survive scene loads.
            var root = new GameObject("SystemStatusMonitor");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1080f, 1920f);
            root.AddComponent<GraphicRaycaster>();
            monitor = root.AddComponent<SystemStatusMonitor>();
        }

        SystemAlertPopup alert = monitor.GetComponentInChildren<SystemAlertPopup>(true);
        if (alert == null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(alertPrefabSource.gameObject, monitor.transform);
            instance.name = "SystemAlertPopup";
            StretchFull(instance.GetComponent<RectTransform>());
            alert = instance.GetComponent<SystemAlertPopup>();
        }

        SerializedObject so = new SerializedObject(monitor);
        so.FindProperty("alertPopup").objectReferenceValue = alert;
        so.FindProperty("dontDestroyOnLoad").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(monitor);

        if (alert != null)
            alert.Hide();
    }

    static NearbyQuestCardView EnsureCardPrefab()
    {
        NearbyQuestCardView existing = AssetDatabase.LoadAssetAtPath<NearbyQuestCardView>(CardPrefabPath);
        if (existing != null)
            return existing;

        var root = new GameObject("NearbyQuestCard", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(NearbyQuestCardView));
        root.GetComponent<LayoutElement>().preferredHeight = 160f;
        root.GetComponent<Image>().color = new Color(0.95f, 0.95f, 0.95f, 1f);

        var thumb = new GameObject("Thumbnail", typeof(RectTransform), typeof(Image));
        thumb.transform.SetParent(root.transform, false);
        var thumbRt = thumb.GetComponent<RectTransform>();
        thumbRt.anchorMin = thumbRt.anchorMax = thumbRt.pivot = new Vector2(0f, 0.5f);
        thumbRt.anchoredPosition = new Vector2(14f, 0f);
        thumbRt.sizeDelta = new Vector2(100f, 100f);
        thumb.GetComponent<Image>().color = new Color(0.72f, 0.72f, 0.76f, 1f);

        TMP_Text name = CreateTmp(root.transform, "Name", "Quest Name", 24, FontStyles.Bold, TextAlignmentOptions.Left);
        PlaceLeft(name.rectTransform, new Vector2(130f, 50f), new Vector2(520f, 32f));

        TMP_Text distance = CreateTmp(root.transform, "Distance", "0 metres away", 18, FontStyles.Normal, TextAlignmentOptions.Left);
        PlaceLeft(distance.rectTransform, new Vector2(130f, 22f), new Vector2(520f, 28f));

        TMP_Text desc = CreateTmp(root.transform, "Description", "Short description", 16, FontStyles.Normal, TextAlignmentOptions.Left);
        PlaceLeft(desc.rectTransform, new Vector2(130f, -10f), new Vector2(520f, 42f));

        TMP_Text status = CreateTmp(root.transform, "Status", "Available", 16, FontStyles.Bold, TextAlignmentOptions.Left);
        PlaceLeft(status.rectTransform, new Vector2(130f, -48f), new Vector2(220f, 24f));

        Button view = EnsureButton(root.transform, "ViewQuestButton", "View Quest",
            new Vector2(-16f, 14f), new Vector2(150f, 42f), new Color(0.12f, 0.45f, 0.28f, 1f));
        var viewRt = view.GetComponent<RectTransform>();
        viewRt.anchorMin = viewRt.anchorMax = viewRt.pivot = new Vector2(1f, 0f);
        viewRt.anchoredPosition = new Vector2(-16f, 14f);

        NearbyQuestCardView viewComp = root.GetComponent<NearbyQuestCardView>();
        SerializedObject so = new SerializedObject(viewComp);
        so.FindProperty("background").objectReferenceValue = root.GetComponent<Image>();
        so.FindProperty("thumbnail").objectReferenceValue = thumb.GetComponent<Image>();
        so.FindProperty("nameText").objectReferenceValue = name;
        so.FindProperty("distanceText").objectReferenceValue = distance;
        so.FindProperty("descriptionText").objectReferenceValue = desc;
        so.FindProperty("statusText").objectReferenceValue = status;
        so.FindProperty("viewButton").objectReferenceValue = view;
        so.FindProperty("viewButtonLabel").objectReferenceValue = view.GetComponentInChildren<TMP_Text>();
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
        Object.DestroyImmediate(root);
        return prefab.GetComponent<NearbyQuestCardView>();
    }

    static SystemAlertPopup EnsureAlertPrefab()
    {
        SystemAlertPopup existing = AssetDatabase.LoadAssetAtPath<SystemAlertPopup>(AlertPrefabPath);
        if (existing != null)
            return existing;

        var root = new GameObject("SystemAlertPopup", typeof(RectTransform), typeof(Image), typeof(SystemAlertPopup));
        StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
        root.GetComponent<Image>().raycastTarget = true;

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(640f, 420f);
        panel.GetComponent<Image>().color = Color.white;

        TMP_Text title = CreateTmp(panel.transform, "Title", "Title", 30, FontStyles.Bold, TextAlignmentOptions.Center);
        PlaceCenter(title.rectTransform, new Vector2(0f, 150f), new Vector2(560f, 44f));

        TMP_Text message = CreateTmp(panel.transform, "Message", "Message", 18, FontStyles.Normal, TextAlignmentOptions.Center);
        PlaceCenter(message.rectTransform, new Vector2(0f, 50f), new Vector2(560f, 120f));

        TMP_Text waiting = CreateTmp(panel.transform, "Waiting", "Waiting…", 16, FontStyles.Italic, TextAlignmentOptions.Center);
        PlaceCenter(waiting.rectTransform, new Vector2(0f, -30f), new Vector2(560f, 32f));

        Button primary = EnsureButton(panel.transform, "PrimaryButton", "Allow",
            new Vector2(-120f, -140f), new Vector2(220f, 52f), new Color(0.12f, 0.45f, 0.28f, 1f));
        Button closeApp = EnsureButton(panel.transform, "CloseAppButton", "Close App",
            new Vector2(120f, -140f), new Vector2(220f, 52f), new Color(0.75f, 0.2f, 0.2f, 1f));

        SystemAlertPopup alert = root.GetComponent<SystemAlertPopup>();
        SerializedObject so = new SerializedObject(alert);
        so.FindProperty("root").objectReferenceValue = root;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("messageText").objectReferenceValue = message;
        so.FindProperty("waitingText").objectReferenceValue = waiting;
        so.FindProperty("primaryButton").objectReferenceValue = primary;
        so.FindProperty("primaryButtonLabel").objectReferenceValue = primary.GetComponentInChildren<TMP_Text>();
        so.FindProperty("closeAppButton").objectReferenceValue = closeApp;
        so.FindProperty("closeAppButtonLabel").objectReferenceValue = closeApp.GetComponentInChildren<TMP_Text>();
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, AlertPrefabPath);
        Object.DestroyImmediate(root);
        return prefab.GetComponent<SystemAlertPopup>();
    }

    static Transform EnsureScroll(Transform parent, string name, Vector2 offsetMin, Vector2 offsetMax)
    {
        DestroyNamed(parent, name);
        var scrollGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollGo.transform.SetParent(parent, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = offsetMin;
        scrollRt.offsetMax = offsetMax;
        scrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);

        ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vpRt = viewport.GetComponent<RectTransform>();
        StretchFull(vpRt);
        viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.02f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;
        scroll.viewport = vpRt;

        var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        var contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.sizeDelta = Vector2.zero;

        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = contentRt;
        return content.transform;
    }

    static Button EnsureButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color color)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;

        TMP_Text tmp = CreateTmp(go.transform, "Label", label, 18, FontStyles.Bold, TextAlignmentOptions.Center);
        tmp.color = Color.white;
        StretchFull(tmp.rectTransform);
        return go.GetComponent<Button>();
    }

    static RectTransform EnsureImage(Transform parent, string name, bool stretch)
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            t = go.transform;
        }

        var rt = t.GetComponent<RectTransform>();
        if (stretch) StretchFull(rt);
        if (t.GetComponent<Image>() == null) t.gameObject.AddComponent<Image>();
        return rt;
    }

    static TMP_Text EnsureTmp(Transform parent, string name, string text, float size, FontStyles style)
    {
        Transform t = parent.Find(name);
        TextMeshProUGUI tmp;
        if (t == null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            tmp = go.AddComponent<TextMeshProUGUI>();
        }
        else
        {
            tmp = t.GetComponent<TextMeshProUGUI>() ?? t.gameObject.AddComponent<TextMeshProUGUI>();
        }

        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    static TMP_Text CreateTmp(Transform parent, string name, string text, float size, FontStyles style, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = Color.black;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void PlaceTop(RectTransform rt, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void PlaceCenter(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void PlaceLeft(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void StretchFull(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void DestroyNamed(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null)
            Object.DestroyImmediate(t.gameObject);
    }
}
#endif
