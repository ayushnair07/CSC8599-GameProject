using System;
using System.Collections.Generic;
using System.Text;
using Firebase.Database;
using Firebase.Extensions;
using UnityEngine;

public class BadgeService : MonoBehaviour
{
    public static BadgeService Instance { get; private set; }

    const string CacheKeyPrefix = "nu_badges_";

    readonly HashSet<string> unlockedIds = new HashSet<string>();

    public event Action OnBadgesChanged;
    public event Action<BadgeDefinition> OnBadgeUnlocked;

    public int UnlockedCount => unlockedIds.Count;
    public int TotalCount => BadgeCatalog.TotalCount;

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

        if (QuestProgressService.Instance != null)
        {
            QuestProgressService.Instance.OnProgressChanged -= HandleProgressChanged;
            QuestProgressService.Instance.OnProgressChanged += HandleProgressChanged;
        }
    }

    private void OnEnable()
    {
        if (PlayerProfileService.Instance != null)
            PlayerProfileService.Instance.OnProfileReady += HandleProfileReady;

        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged += HandleProgressChanged;
    }

    private void OnDisable()
    {
        if (PlayerProfileService.Instance != null)
            PlayerProfileService.Instance.OnProfileReady -= HandleProfileReady;

        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged -= HandleProgressChanged;
    }

    void HandleProfileReady(PlayerProfile profile)
    {
        unlockedIds.Clear();

        if (profile?.trophyIds != null)
        {
            for (int i = 0; i < profile.trophyIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(profile.trophyIds[i]))
                    unlockedIds.Add(profile.trophyIds[i]);
            }
        }

        if (profile != null && !string.IsNullOrEmpty(profile.userId))
        {
            LoadLocalCache(profile.userId);
            SyncProfile(profile);
            SaveLocalCache(profile.userId);
        }

        OnBadgesChanged?.Invoke();
        Debug.Log($"[Badges] Loaded {unlockedIds.Count}/{TotalCount} for {(profile != null ? profile.email : "?")}");
    }

    void HandleProgressChanged()
    {
        EvaluateAndAward(showToasts: false);
        OnBadgesChanged?.Invoke();
    }

    public bool IsUnlocked(string badgeId)
    {
        return !string.IsNullOrEmpty(badgeId) && unlockedIds.Contains(badgeId);
    }

    public IReadOnlyList<BadgeDefinition> GetAll() => BadgeCatalog.All;

    public List<BadgeDefinition> EvaluateAfterProgress(bool showToasts = true)
    {
        return EvaluateAndAward(showToasts);
    }

    List<BadgeDefinition> EvaluateAndAward(bool showToasts)
    {
        var newlyUnlocked = new List<BadgeDefinition>();

        int questCount = QuestProgressService.Instance != null
            ? QuestProgressService.Instance.CompletedCount
            : 0;

        int photoCount = QuestProgressService.Instance != null
            ? QuestProgressService.Instance.PhotosTaken
            : 0;

        int totalQuests = QuestManager.Instance != null && QuestManager.Instance.Quests != null
            ? QuestManager.Instance.Quests.Count
            : 23;

        foreach (BadgeDefinition badge in BadgeCatalog.All)
        {
            if (badge == null || IsUnlocked(badge.id))
                continue;

            if (!MeetsRule(badge, questCount, photoCount, totalQuests))
                continue;

            if (Unlock(badge, showToasts))
                newlyUnlocked.Add(badge);
        }

        return newlyUnlocked;
    }

    static bool MeetsRule(BadgeDefinition badge, int questCount, int photoCount, int totalQuests)
    {
        switch (badge.rule)
        {
            case BadgeUnlockRule.TakeFirstPhoto:
                return photoCount >= 1;
            case BadgeUnlockRule.CompleteQuestCount:
                if (badge.ruleValue < 0)
                    return questCount >= totalQuests && totalQuests > 0;
                return questCount >= badge.ruleValue;
            default:
                return false;
        }
    }

    bool Unlock(BadgeDefinition badge, bool showToast)
    {
        if (!unlockedIds.Add(badge.id))
            return false;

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
            WriteBadgeToFirebase(userId, badge.id);
        }

        OnBadgeUnlocked?.Invoke(badge);
        OnBadgesChanged?.Invoke();

        if (showToast && QuestManager.Instance != null)
        {
            QuestManager.Instance.ShowToast(
                $"Badge Unlocked!\n{badge.displayName}\n{badge.description}");
        }

        Debug.Log($"[Badges] Unlocked {badge.id}");
        return true;
    }

    void SyncProfile(PlayerProfile profile)
    {
        if (profile == null)
            return;

        profile.trophyIds = new List<string>(unlockedIds);
    }

    void WriteBadgeToFirebase(string userId, string badgeId)
    {
        DatabaseReference userRef = PlayerProfileService.Instance != null
            ? PlayerProfileService.Instance.GetUserReference(userId)
            : null;

        if (userRef == null)
            return;

        userRef.Child("trophies").Child(badgeId).SetValueAsync(true)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                    Debug.LogWarning($"[Badges] Firebase save failed: {task.Exception?.GetBaseException().Message}");
            });
    }

    void SaveLocalCache(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return;

        var sb = new StringBuilder();
        bool first = true;
        foreach (string id in unlockedIds)
        {
            if (!first) sb.Append('|');
            sb.Append(id);
            first = false;
        }

        PlayerPrefs.SetString(CacheKeyPrefix + userId, sb.ToString());
        PlayerPrefs.Save();
    }

    void LoadLocalCache(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return;

        string raw = PlayerPrefs.GetString(CacheKeyPrefix + userId, string.Empty);
        if (string.IsNullOrEmpty(raw))
            return;

        string[] parts = raw.Split('|');
        for (int i = 0; i < parts.Length; i++)
        {
            if (!string.IsNullOrEmpty(parts[i]))
                unlockedIds.Add(parts[i]);
        }
    }

    public void Clear()
    {
        unlockedIds.Clear();
        OnBadgesChanged?.Invoke();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
