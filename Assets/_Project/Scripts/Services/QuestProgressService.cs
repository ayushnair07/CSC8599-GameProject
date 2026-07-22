using System;
using System.Collections.Generic;
using System.Text;
using Firebase.Database;
using Firebase.Extensions;
using UnityEngine;

public class QuestProgressService : MonoBehaviour
{
    public static QuestProgressService Instance { get; private set; }

    const string QuestCachePrefix = "nu_quest_completed_";
    const string PhotoCachePrefix = "nu_photos_taken_";

    readonly HashSet<string> completedIds = new HashSet<string>();

    public event Action OnProgressChanged;

    public int CompletedCount => completedIds.Count;
    public int PhotosTaken { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (PlayerProfileService.Instance != null)
        {
            PlayerProfileService.Instance.OnProfileReady -= HandleProfileReady;
            PlayerProfileService.Instance.OnProfileReady += HandleProfileReady;

            if (PlayerProfileService.Instance.IsProfileReady)
                HandleProfileReady(PlayerProfileService.Instance.CurrentProfile);
        }
    }

    private void OnEnable()
    {
        if (PlayerProfileService.Instance != null)
            PlayerProfileService.Instance.OnProfileReady += HandleProfileReady;
    }

    private void OnDisable()
    {
        if (PlayerProfileService.Instance != null)
            PlayerProfileService.Instance.OnProfileReady -= HandleProfileReady;
    }

    void HandleProfileReady(PlayerProfile profile)
    {
        completedIds.Clear();
        PhotosTaken = profile != null ? profile.photosTaken : 0;

        if (profile?.completedQuestIds != null)
        {
            for (int i = 0; i < profile.completedQuestIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(profile.completedQuestIds[i]))
                    completedIds.Add(profile.completedQuestIds[i]);
            }
        }

        if (profile != null && !string.IsNullOrEmpty(profile.userId))
        {
            LoadLocalCache(profile.userId);
            SyncProfile(profile);
            SaveLocalCache(profile.userId);
        }

        OnProgressChanged?.Invoke();
        Debug.Log($"[QuestProgress] Loaded quests={completedIds.Count} photos={PhotosTaken} for {(profile != null ? profile.email : "?")}");
    }

    public bool IsCompleted(string questId)
    {
        return !string.IsNullOrEmpty(questId) && completedIds.Contains(questId);
    }

    public List<BadgeDefinition> RegisterPhotoForQuest(string questId)
    {
        // Every photo counts, but a quest can only be completed once.
        PhotosTaken++;

        bool newlyCompleted = false;
        if (!string.IsNullOrEmpty(questId))
            newlyCompleted = completedIds.Add(questId);

        PlayerProfile profile = PlayerProfileService.Instance != null
            ? PlayerProfileService.Instance.CurrentProfile
            : null;

        string userId = profile != null
            ? profile.userId
            : FirebaseAuthManager.Instance != null ? FirebaseAuthManager.Instance.UserId : null;

        SyncProfile(profile);

        if (!string.IsNullOrEmpty(userId))
        {
            SaveLocalCache(userId);
            WriteToFirebase(userId, questId, newlyCompleted);
        }

        OnProgressChanged?.Invoke();

        List<BadgeDefinition> unlocked = BadgeService.Instance != null
            ? BadgeService.Instance.EvaluateAfterProgress(showToasts: false)
            : new List<BadgeDefinition>();

        Debug.Log($"[QuestProgress] Photo registered. quest={questId} newComplete={newlyCompleted} photos={PhotosTaken}");
        return unlocked;
    }

    public void Clear()
    {
        completedIds.Clear();
        PhotosTaken = 0;
        OnProgressChanged?.Invoke();
    }

    void SyncProfile(PlayerProfile profile)
    {
        if (profile == null)
            return;

        profile.completedQuestIds = new List<string>(completedIds);
        profile.questsCompleted = completedIds.Count;
        profile.photosTaken = PhotosTaken;
    }

    void WriteToFirebase(string userId, string questId, bool writeQuestCompletion)
    {
        DatabaseReference userRef = PlayerProfileService.Instance != null
            ? PlayerProfileService.Instance.GetUserReference(userId)
            : null;

        if (userRef == null)
            return;

        userRef.Child("stats").Child("photosTaken").SetValueAsync(PhotosTaken)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                    Debug.LogWarning($"[QuestProgress] photosTaken save failed: {task.Exception?.GetBaseException().Message}");
            });
        userRef.Child("stats").Child("locationsExplored").SetValueAsync(completedIds.Count)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                    Debug.LogWarning($"[QuestProgress] locationsExplored save failed: {task.Exception?.GetBaseException().Message}");
            });

        if (writeQuestCompletion && !string.IsNullOrEmpty(questId))
        {
            userRef.Child("quests").Child("completedQuestIds").Child(questId).SetValueAsync(true)
                .ContinueWithOnMainThread(task =>
                {
                    if (task.IsFaulted)
                        Debug.LogWarning($"[QuestProgress] quest save failed: {task.Exception?.GetBaseException().Message}");
                    else
                        Debug.Log($"[QuestProgress] Saved quest '{questId}' for user {userId}");
                });
        }
    }

    void SaveLocalCache(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return;

        var sb = new StringBuilder();
        bool first = true;
        foreach (string id in completedIds)
        {
            if (!first) sb.Append('|');
            sb.Append(id);
            first = false;
        }

        PlayerPrefs.SetString(QuestCachePrefix + userId, sb.ToString());
        PlayerPrefs.SetInt(PhotoCachePrefix + userId, PhotosTaken);
        PlayerPrefs.Save();
    }

    void LoadLocalCache(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return;

        string raw = PlayerPrefs.GetString(QuestCachePrefix + userId, string.Empty);
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrEmpty(parts[i]))
                    completedIds.Add(parts[i]);
            }
        }

        int cachedPhotos = PlayerPrefs.GetInt(PhotoCachePrefix + userId, 0);
        if (cachedPhotos > PhotosTaken)
            PhotosTaken = cachedPhotos;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
