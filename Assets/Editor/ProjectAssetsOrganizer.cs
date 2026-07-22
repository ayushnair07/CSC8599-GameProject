#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Moves project scripts/art/prefabs into Assets/_Project/* while preserving GUIDs.
/// Batch: -executeMethod ProjectAssetsOrganizer.OrganizeBatch
/// </summary>
public static class ProjectAssetsOrganizer
{
    public static void OrganizeMenu()
    {
        if (Organize())
            EditorUtility.DisplayDialog("Organize Assets", "Project files moved under Assets/_Project.", "OK");
    }

    public static void OrganizeBatch()
    {
        bool ok = Organize();
        EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool Organize()
    {
        var moves = new List<(string from, string to)>
        {
            // Auth
            ("Assets/FirebaseAuthManager.cs", "Assets/_Project/Scripts/Auth/FirebaseAuthManager.cs"),
            ("Assets/FirebaseAuthUI.cs", "Assets/_Project/Scripts/Auth/FirebaseAuthUI.cs"),
            ("Assets/MicrosoftAuth.cs", "Assets/_Project/Scripts/Auth/MicrosoftAuth.cs"),

            // Badges
            ("Assets/BadgeCatalog.cs", "Assets/_Project/Scripts/Badges/BadgeCatalog.cs"),
            ("Assets/BadgeDefinition.cs", "Assets/_Project/Scripts/Badges/BadgeDefinition.cs"),
            ("Assets/BadgeService.cs", "Assets/_Project/Scripts/Badges/BadgeService.cs"),
            ("Assets/BadgeRowView.cs", "Assets/_Project/Scripts/Badges/BadgeRowView.cs"),

            // Map
            ("Assets/MapLoader.cs", "Assets/_Project/Scripts/Map/MapLoader.cs"),
            ("Assets/MapPinManager.cs", "Assets/_Project/Scripts/Map/MapPinManager.cs"),
            ("Assets/QuestMapboxHost.cs", "Assets/_Project/Scripts/Map/QuestMapboxHost.cs"),
            ("Assets/QuestMapController.cs", "Assets/_Project/Scripts/Map/QuestMapController.cs"),
            ("Assets/QuestMapGestureInput.cs", "Assets/_Project/Scripts/Map/QuestMapGestureInput.cs"),
            ("Assets/QuestWorldPin.cs", "Assets/_Project/Scripts/Map/QuestWorldPin.cs"),
            ("Assets/QuestPinView.cs", "Assets/_Project/Scripts/Map/QuestPinView.cs"),

            // Profile
            ("Assets/PlayerProfile.cs", "Assets/_Project/Scripts/Profile/PlayerProfile.cs"),
            ("Assets/PlayerProfileService.cs", "Assets/_Project/Scripts/Profile/PlayerProfileService.cs"),
            ("Assets/ProfileUI.cs", "Assets/_Project/Scripts/Profile/ProfileUI.cs"),

            // Quests
            ("Assets/QuestCatalog.cs", "Assets/_Project/Scripts/Quests/QuestCatalog.cs"),
            ("Assets/QuestDatabase.cs", "Assets/_Project/Scripts/Quests/QuestDatabase.cs"),
            ("Assets/QuestDefinition.cs", "Assets/_Project/Scripts/Quests/QuestDefinition.cs"),
            ("Assets/QuestManager.cs", "Assets/_Project/Scripts/Quests/QuestManager.cs"),

            // Services
            ("Assets/GPSManager.cs", "Assets/_Project/Scripts/Services/GPSManager.cs"),
            ("Assets/QuestProgressService.cs", "Assets/_Project/Scripts/Services/QuestProgressService.cs"),

            // AR
            ("Assets/ARPhotoCapturer.cs", "Assets/_Project/Scripts/AR/ARPhotoCapturer.cs"),
            ("Assets/ARPopupController.cs", "Assets/_Project/Scripts/AR/ARPopupController.cs"),

            // UI
            ("Assets/UI_Manager.cs", "Assets/_Project/Scripts/UI/UI_Manager.cs"),
            ("Assets/HomeButtonGroup.cs", "Assets/_Project/Scripts/UI/HomeButtonGroup.cs"),
            ("Assets/HomeButtonUI.cs", "Assets/_Project/Scripts/UI/HomeButtonUI.cs"),
            ("Assets/HomeDiscoverUI.cs", "Assets/_Project/Scripts/UI/HomeDiscoverUI.cs"),

            // Utilities
            ("Assets/GeoUtil.cs", "Assets/_Project/Scripts/Utilities/GeoUtil.cs"),

            // Prefabs
            ("Assets/Pin Prefab.prefab", "Assets/_Project/Prefabs/Pin Prefab.prefab"),
            ("Assets/Prefabs/UI/HomeBottomButtons.prefab", "Assets/_Project/Prefabs/UI/HomeBottomButtons.prefab"),
            ("Assets/UI/Profile/BadgeRow.prefab", "Assets/_Project/UI/Profile/BadgeRow.prefab"),

            // Art
            ("Assets/capture.png", "Assets/_Project/Art/UI/capture.png"),
            ("Assets/wordmark-logo-reading--newcastle-odyssey--in-bold-.png", "Assets/_Project/Art/UI/newcastle-odyssey-wordmark.png"),

            // Config backups (keep live google-services.json at Assets root for Firebase)
            ("Assets/google-services 1.json", "Assets/_Project/Config/google-services.backup.json"),

            // Settings clutter
            ("Assets/DefaultVolumeProfile.asset", "Assets/Settings/DefaultVolumeProfile.asset"),
        };

        EnsureFolders(new[]
        {
            "Assets/_Project",
            "Assets/_Project/Scripts",
            "Assets/_Project/Scripts/Auth",
            "Assets/_Project/Scripts/Badges",
            "Assets/_Project/Scripts/Map",
            "Assets/_Project/Scripts/Profile",
            "Assets/_Project/Scripts/Quests",
            "Assets/_Project/Scripts/Services",
            "Assets/_Project/Scripts/AR",
            "Assets/_Project/Scripts/UI",
            "Assets/_Project/Scripts/Utilities",
            "Assets/_Project/Prefabs",
            "Assets/_Project/Prefabs/UI",
            "Assets/_Project/UI",
            "Assets/_Project/UI/Profile",
            "Assets/_Project/Art",
            "Assets/_Project/Art/UI",
            "Assets/_Project/Config",
            "Assets/_Project/Data",
            "Assets/_Project/Data/Quests",
            "Assets/Settings",
        });

        int moved = 0;
        int skipped = 0;
        foreach ((string from, string to) in moves)
        {
            if (!File.Exists(from) && !AssetDatabase.LoadMainAssetAtPath(from))
            {
                skipped++;
                continue;
            }

            if (AssetDatabase.LoadMainAssetAtPath(to) != null || File.Exists(to))
            {
                Debug.LogWarning($"[Organize] Target exists, skip: {to}");
                skipped++;
                continue;
            }

            string err = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(err))
            {
                Debug.LogError($"[Organize] Failed {from} → {to}: {err}");
                return false;
            }

            moved++;
            Debug.Log($"[Organize] {from} → {to}");
        }

        // Update editor path constants that pointed at old locations.
        TryRewriteEditorPaths();

        // Clean empty leftover folders (best effort).
        TryDeleteEmptyFolder("Assets/UI/Profile");
        TryDeleteEmptyFolder("Assets/UI");
        TryDeleteEmptyFolder("Assets/Prefabs/UI");
        TryDeleteEmptyFolder("Assets/Prefabs");

        AssetDatabase.Refresh();
        Debug.Log($"[Organize] Done. Moved {moved}, skipped {skipped}.");
        return true;
    }

    static void EnsureFolders(string[] folders)
    {
        foreach (string folder in folders)
        {
            if (AssetDatabase.IsValidFolder(folder))
                continue;

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string name = Path.GetFileName(folder);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
                continue;

            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolders(new[] { parent });

            AssetDatabase.CreateFolder(parent, name);
        }
    }

    static void TryRewriteEditorPaths()
    {
        RewriteFile(
            "Assets/Editor/ProfileUISceneSetup.cs",
            "Assets/UI/Profile",
            "Assets/_Project/UI/Profile");

        RewriteFile(
            "Assets/Editor/QuestDatabaseMenu.cs",
            "Assets/Quests/QuestDatabase.asset",
            "Assets/_Project/Data/Quests/QuestDatabase.asset");

        RewriteFile(
            "Assets/Editor/QuestDatabaseMenu.cs",
            "AssetDatabase.IsValidFolder(\"Assets/Quests\")",
            "AssetDatabase.IsValidFolder(\"Assets/_Project/Data/Quests\")");

        // CreateFolder parent/name API — update if present.
        RewriteFile(
            "Assets/Editor/QuestDatabaseMenu.cs",
            "AssetDatabase.CreateFolder(\"Assets\", \"Quests\")",
            "AssetDatabase.CreateFolder(\"Assets/_Project/Data\", \"Quests\")");
    }

    static void RewriteFile(string path, string oldText, string newText)
    {
        if (!File.Exists(path))
            return;

        string text = File.ReadAllText(path);
        if (!text.Contains(oldText))
            return;

        File.WriteAllText(path, text.Replace(oldText, newText));
        AssetDatabase.ImportAsset(path);
    }

    static void TryDeleteEmptyFolder(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder))
            return;

        string[] remaining = AssetDatabase.FindAssets(string.Empty, new[] { folder });
        if (remaining != null && remaining.Length > 0)
            return;

        AssetDatabase.DeleteAsset(folder);
    }
}
#endif
