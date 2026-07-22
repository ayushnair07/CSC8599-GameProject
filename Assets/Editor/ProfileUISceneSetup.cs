#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Batch: -executeMethod ProfileUISceneSetup.SetupBatch
/// </summary>
public static class ProfileUISceneSetup
{
    const string ScenePath = "Assets/Scenes/AR_Quest.unity";
    const string PrefabFolder = "Assets/_Project/UI/Profile";
    const string BadgePrefabPath = PrefabFolder + "/BadgeRow.prefab";
    public static void Setup()
    {
        if (!SetupInternal(showDialog: true))
            return;

        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(
            "Profile UI Ready",
            "Profile panel is under ProfileArea and linked to ProfileUI.\n\n" +
            "Drop your images on Avatar, PanelBackground, Stat*Icon, and BadgeRow Icon.",
            "OK");
    }

    public static void SetupBatch()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("[ProfileUISceneSetup] Scene not found: " + ScenePath);
            EditorApplication.Exit(1);
            return;
        }

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        bool ok = SetupInternal(showDialog: false);
        if (!ok)
        {
            EditorApplication.Exit(1);
            return;
        }

        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[ProfileUISceneSetup] Profile UI created, wired, and scene saved.");
        EditorApplication.Exit(0);
    }

    static bool SetupInternal(bool showDialog)
    {
        ProfileUI profileUi = Object.FindFirstObjectByType<ProfileUI>(FindObjectsInactive.Include);
        if (profileUi == null)
        {
            string msg = "No ProfileUI found. Open AR_Quest and ensure ProfileArea has ProfileUI.";
            Debug.LogError("[ProfileUISceneSetup] " + msg);
            if (showDialog)
                EditorUtility.DisplayDialog("Profile UI", msg, "OK");
            return false;
        }

        Transform root = profileUi.transform;
        Directory.CreateDirectory(PrefabFolder);

        BadgeRowView badgePrefab = EnsureBadgeRowPrefab();

        string[] wipe =
        {
            "Map", "ProfileTitle", "ProfileName", "ProfileEmail",
            "StatLocations", "StatPhotos", "StatBadges", "BadgeHeader",
            "BadgeScroll", "LogoutButton", "TitleLabel", "DisplayNameText",
            "EmailText", "LocationsLabel", "LocationsValueText", "PhotosLabel",
            "PhotosValueText", "BadgesLabel", "BadgesValueText", "BadgeCollectionLabel",
            "PanelBackground", "StatLocationsIcon", "StatPhotosIcon", "StatBadgesIcon"
        };
        foreach (string n in wipe)
            DestroyNamed(root, n);

        RectTransform panelBg = EnsureImage(root, "PanelBackground", stretch: true);
        panelBg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.96f);
        panelBg.SetAsFirstSibling();

        Transform avatarTransform = root.Find("Avatar") ?? root.Find("RawImage");
        if (avatarTransform == null)
        {
            var avatarGo = new GameObject("Avatar", typeof(RectTransform), typeof(RawImage));
            avatarGo.transform.SetParent(root, false);
            avatarGo.GetComponent<RawImage>().color = new Color(0.85f, 0.85f, 0.9f, 1f);
            avatarTransform = avatarGo.transform;
        }
        else
        {
            avatarTransform.name = "Avatar";
            if (avatarTransform.GetComponent<RawImage>() == null)
                avatarTransform.gameObject.AddComponent<RawImage>().color = new Color(0.85f, 0.85f, 0.9f, 1f);
        }

        RectTransform avatarRt = avatarTransform.GetComponent<RectTransform>();
        avatarRt.anchorMin = avatarRt.anchorMax = new Vector2(0.5f, 1f);
        avatarRt.pivot = new Vector2(0.5f, 1f);
        avatarRt.anchoredPosition = new Vector2(0f, -28f);
        avatarRt.sizeDelta = new Vector2(128f, 128f);

        TMP_Text title = EnsureTmp(root, "TitleLabel", "Profile", 34, FontStyles.Bold);
        PlaceTop(title.rectTransform, -170f, 920f, 44f);

        TMP_Text nameText = EnsureTmp(root, "DisplayNameText", "Display Name", 26, FontStyles.Bold);
        PlaceTop(nameText.rectTransform, -220f, 920f, 40f);

        TMP_Text emailText = EnsureTmp(root, "EmailText", "email@newcastle.ac.uk", 18, FontStyles.Normal);
        PlaceTop(emailText.rectTransform, -258f, 920f, 32f);

        EnsureStatIcon(root, "StatLocationsIcon", new Vector2(-260f, -300f));
        EnsureStatIcon(root, "StatPhotosIcon", new Vector2(0f, -300f));
        EnsureStatIcon(root, "StatBadgesIcon", new Vector2(260f, -300f));

        EnsureTmp(root, "LocationsLabel", "Locations Explored", 16, FontStyles.Normal);
        PlaceTop(root.Find("LocationsLabel").GetComponent<RectTransform>(), -360f, 280f, 28f, x: -260f);
        TMP_Text locationsValue = EnsureTmp(root, "LocationsValueText", "0 / 23", 22, FontStyles.Bold);
        PlaceTop(locationsValue.rectTransform, -388f, 280f, 32f, x: -260f);

        EnsureTmp(root, "PhotosLabel", "Photos Taken", 16, FontStyles.Normal);
        PlaceTop(root.Find("PhotosLabel").GetComponent<RectTransform>(), -360f, 280f, 28f);
        TMP_Text photosValue = EnsureTmp(root, "PhotosValueText", "0", 22, FontStyles.Bold);
        PlaceTop(photosValue.rectTransform, -388f, 280f, 32f);

        EnsureTmp(root, "BadgesLabel", "Badges Unlocked", 16, FontStyles.Normal);
        PlaceTop(root.Find("BadgesLabel").GetComponent<RectTransform>(), -360f, 280f, 28f, x: 260f);
        TMP_Text badgesValue = EnsureTmp(root, "BadgesValueText", "0 / 7", 22, FontStyles.Bold);
        PlaceTop(badgesValue.rectTransform, -388f, 280f, 32f, x: 260f);

        EnsureTmp(root, "BadgeCollectionLabel", "Badge Collection", 24, FontStyles.Bold);
        PlaceTop(root.Find("BadgeCollectionLabel").GetComponent<RectTransform>(), -430f, 920f, 36f);

        Transform badgeContent = EnsureBadgeScroll(root);
        Button logout = EnsureLogoutButton(root);

        SerializedObject so = new SerializedObject(profileUi);
        so.FindProperty("nameText").objectReferenceValue = nameText;
        so.FindProperty("emailText").objectReferenceValue = emailText;
        so.FindProperty("avatarRawImage").objectReferenceValue = avatarRt.GetComponent<RawImage>();
        so.FindProperty("locationsText").objectReferenceValue = locationsValue;
        so.FindProperty("photosText").objectReferenceValue = photosValue;
        so.FindProperty("badgesText").objectReferenceValue = badgesValue;
        so.FindProperty("badgeListContent").objectReferenceValue = badgeContent;
        so.FindProperty("badgeRowPrefab").objectReferenceValue = badgePrefab;
        so.FindProperty("logoutButton").objectReferenceValue = logout;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(profileUi);
        EditorSceneManager.MarkSceneDirty(profileUi.gameObject.scene);
        return true;
    }

    static void EnsureStatIcon(Transform root, string name, Vector2 anchoredPos)
    {
        RectTransform rt = EnsureImage(root, name, stretch: false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(48f, 48f);
        rt.GetComponent<Image>().color = new Color(0.75f, 0.78f, 0.85f, 1f);
    }

    static BadgeRowView EnsureBadgeRowPrefab()
    {
        BadgeRowView existing = AssetDatabase.LoadAssetAtPath<BadgeRowView>(BadgePrefabPath);
        if (existing != null)
            return existing;

        var rootGo = new GameObject("BadgeRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(BadgeRowView));
        rootGo.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 88f);
        rootGo.GetComponent<LayoutElement>().preferredHeight = 88f;
        rootGo.GetComponent<Image>().color = new Color(0.9f, 0.9f, 0.9f, 1f);

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(rootGo.transform, false);
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = iconRt.anchorMax = iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(16f, 0f);
        iconRt.sizeDelta = new Vector2(56f, 56f);
        iconGo.GetComponent<Image>().color = new Color(0.7f, 0.75f, 0.85f, 1f);

        TMP_Text title = CreateChildTmp(rootGo.transform, "Title", "Badge Name", 20, FontStyles.Bold);
        var titleRt = title.rectTransform;
        titleRt.anchorMin = titleRt.anchorMax = titleRt.pivot = new Vector2(0f, 0.5f);
        titleRt.anchoredPosition = new Vector2(88f, 16f);
        titleRt.sizeDelta = new Vector2(620f, 28f);
        title.alignment = TextAlignmentOptions.Left;

        TMP_Text detail = CreateChildTmp(rootGo.transform, "Detail", "Requirement", 16, FontStyles.Normal);
        var detailRt = detail.rectTransform;
        detailRt.anchorMin = detailRt.anchorMax = detailRt.pivot = new Vector2(0f, 0.5f);
        detailRt.anchoredPosition = new Vector2(88f, -14f);
        detailRt.sizeDelta = new Vector2(620f, 36f);
        detail.alignment = TextAlignmentOptions.Left;

        BadgeRowView view = rootGo.GetComponent<BadgeRowView>();
        SerializedObject viewSo = new SerializedObject(view);
        viewSo.FindProperty("titleText").objectReferenceValue = title;
        viewSo.FindProperty("detailText").objectReferenceValue = detail;
        viewSo.FindProperty("background").objectReferenceValue = rootGo.GetComponent<Image>();
        viewSo.FindProperty("icon").objectReferenceValue = iconGo.GetComponent<Image>();
        viewSo.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory(PrefabFolder);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rootGo, BadgePrefabPath);
        Object.DestroyImmediate(rootGo);
        return prefab.GetComponent<BadgeRowView>();
    }

    static Transform EnsureBadgeScroll(Transform root)
    {
        Transform existing = root.Find("BadgeScroll");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        var scrollGo = new GameObject("BadgeScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollGo.transform.SetParent(root, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0f, 0f);
        scrollRt.anchorMax = new Vector2(1f, 1f);
        scrollRt.offsetMin = new Vector2(24f, 110f);
        scrollRt.offsetMax = new Vector2(-24f, -460f);
        scrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);

        ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero;
        vpRt.offsetMax = Vector2.zero;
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
        layout.spacing = 10f;
        layout.padding = new RectOffset(6, 6, 6, 6);
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = contentRt;
        return content.transform;
    }

    static Button EnsureLogoutButton(Transform root)
    {
        DestroyNamed(root, "LogoutButton");
        var go = new GameObject("LogoutButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(root, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 40f);
        rt.sizeDelta = new Vector2(240f, 56f);
        go.GetComponent<Image>().color = new Color(0.75f, 0.2f, 0.2f, 1f);

        TMP_Text label = CreateChildTmp(go.transform, "Label", "Logout", 22, FontStyles.Bold);
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        var labelRt = label.rectTransform;
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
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
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        if (t.GetComponent<Image>() == null)
            t.gameObject.AddComponent<Image>();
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
            tmp = t.GetComponent<TextMeshProUGUI>();
            if (tmp == null)
                tmp = t.gameObject.AddComponent<TextMeshProUGUI>();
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

    static TMP_Text CreateChildTmp(Transform parent, string name, string text, float size, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = Color.black;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    static void PlaceTop(RectTransform rt, float y, float width, float height, float x = 0f)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
    }

    static void DestroyNamed(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null)
            Object.DestroyImmediate(t.gameObject);
    }
}
#endif
