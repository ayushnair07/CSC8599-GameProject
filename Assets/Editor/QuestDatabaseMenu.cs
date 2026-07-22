using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates/wires QuestDatabase.asset.
/// </summary>
public static class QuestDatabaseMenu
{
    const string AssetPath = "Assets/_Project/Data/Quests/QuestDatabase.asset";
    const string ScenePath = "Assets/Scenes/AR_Quest.unity";
    public static void CreateDatabaseAsset()
    {
        QuestDatabase db = LoadOrCreateDatabase(seedFromCatalog: true);
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = db;
        Debug.Log($"[QuestDatabase] {AssetPath} ready with {db.Count} quests.");
    }
    public static void SetupInScene()
    {
        SetupBatch();
    }

    public static void SetupBatch()
    {
        QuestDatabase db = LoadOrCreateDatabase(seedFromCatalog: true);
        WireQuestManager(db);
        AssetDatabase.SaveAssets();
        Debug.Log($"[QuestDatabase] Asset wired to QuestManager ({db.Count} quests).");
    }
    public static void ResetFromCatalog()
    {
        if (!EditorUtility.DisplayDialog(
                "Reset Quest Database",
                "Overwrite the QuestDatabase asset with the built-in QuestCatalog list? Manual edits will be lost.",
                "Reset",
                "Cancel"))
            return;

        QuestDatabase db = LoadOrCreateDatabase(seedFromCatalog: true);
        db.quests = QuestCatalog.CreateAll();
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        Selection.activeObject = db;
        Debug.Log($"[QuestDatabase] Reset {AssetPath} from catalog ({db.Count} quests).");
    }

    static QuestDatabase LoadOrCreateDatabase(bool seedFromCatalog)
    {
        EnsureFolders();

        QuestDatabase db = AssetDatabase.LoadAssetAtPath<QuestDatabase>(AssetPath);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<QuestDatabase>();
            if (seedFromCatalog)
                db.quests = QuestCatalog.CreateAll();
            AssetDatabase.CreateAsset(db, AssetPath);
        }
        else if (seedFromCatalog && (db.quests == null || db.quests.Count == 0))
        {
            db.quests = QuestCatalog.CreateAll();
            EditorUtility.SetDirty(db);
        }

        AssetDatabase.SaveAssets();
        return db;
    }

    static void WireQuestManager(QuestDatabase db)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        QuestManager manager = Object.FindFirstObjectByType<QuestManager>();
        if (manager == null)
        {
            Debug.LogError("[QuestDatabase] QuestManager not found in AR_Quest scene.");
            return;
        }

        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("database").objectReferenceValue = db;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            AssetDatabase.CreateFolder("Assets", "_Project");
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Data"))
            AssetDatabase.CreateFolder("Assets/_Project", "Data");
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Quests"))
            AssetDatabase.CreateFolder("Assets/_Project/Data", "Quests");
    }
}
