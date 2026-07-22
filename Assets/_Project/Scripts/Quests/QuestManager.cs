using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Data")]
    [SerializeField] private QuestDatabase database;

    [Header("UI")]
    [SerializeField] private TMP_Text progressLabel;
    [SerializeField] private QuestToastView toastView;

    [Header("Toast")]
    [SerializeField] private float toastSeconds = 2.5f;

    public IReadOnlyList<QuestDefinition> Quests { get; private set; }
    public string ActiveQuestId { get; private set; }
    public QuestDefinition SelectedQuest { get; private set; }

    public event Action OnQuestsChanged;
    public event Action<QuestDefinition, bool> OnProximityChanged;

    float toastTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        EnsureDatabase();
    }

    private void OnEnable()
    {
        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged += RefreshProgressLabel;
    }

    private void Start()
    {
        if (QuestProgressService.Instance != null)
        {
            QuestProgressService.Instance.OnProgressChanged -= RefreshProgressLabel;
            QuestProgressService.Instance.OnProgressChanged += RefreshProgressLabel;
        }

        RefreshProgressLabel();
    }

    private void Update()
    {
        if (toastView == null || toastTimer <= 0f)
            return;

        toastTimer -= Time.deltaTime;
        if (toastTimer <= 0f)
            HideToastIfNeeded();
    }

    private void OnDisable()
    {
        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged -= RefreshProgressLabel;
    }

    void EnsureDatabase()
    {
        if (database == null)
        {
            Debug.LogError("[QuestManager] Assign QuestDatabase asset on Quest Manager.");
            Quests = System.Array.Empty<QuestDefinition>();
            return;
        }

        if (database.quests == null || database.quests.Count == 0)
        {
            Debug.LogError("[QuestManager] QuestDatabase has no quests. Edit the asset in the Inspector.");
            Quests = System.Array.Empty<QuestDefinition>();
            return;
        }

        Quests = database.quests;
    }

    public QuestDefinition GetQuest(string id)
    {
        return database != null ? database.GetById(id) : null;
    }

    public bool IsCompleted(string questId)
    {
        return QuestProgressService.Instance != null && QuestProgressService.Instance.IsCompleted(questId);
    }

    public bool IsWithinRadius(QuestDefinition quest, float playerLat, float playerLng)
    {
        if (quest == null)
            return false;

        float distance = GeoUtil.DistanceMetres(playerLat, playerLng, quest.latitude, quest.longitude);
        return distance <= quest.triggerRadiusMetres;
    }

    public float GetDistanceMetres(QuestDefinition quest, float playerLat, float playerLng)
    {
        if (quest == null)
            return float.MaxValue;

        return GeoUtil.DistanceMetres(playerLat, playerLng, quest.latitude, quest.longitude);
    }

    public void SelectQuest(QuestDefinition quest)
    {
        SelectedQuest = quest;
    }

    public void BeginArForQuest(string questId)
    {
        ActiveQuestId = questId;
        SelectedQuest = GetQuest(questId);
        Debug.Log($"[QuestManager] AR started for {questId}");
    }

    public void CompleteActiveQuestFromPhoto()
    {
        if (string.IsNullOrEmpty(ActiveQuestId))
        {
            Debug.LogWarning("[QuestManager] Photo taken but no active quest.");
            return;
        }

        string questId = ActiveQuestId;
        string questName = SelectedQuest != null ? SelectedQuest.displayName : questId;
        bool wasAlreadyComplete = IsCompleted(questId);

        List<BadgeDefinition> newBadges = QuestProgressService.Instance != null
            ? QuestProgressService.Instance.RegisterPhotoForQuest(questId)
            : new List<BadgeDefinition>();

        ActiveQuestId = null;

        UI_Manager ui = FindFirstObjectByType<UI_Manager>();
        if (ui != null)
            ui.ExitArToMap();

        string message = wasAlreadyComplete
            ? $"Photo saved!\n{questName}\n(Already explored — replay)"
            : $"Quest complete!\n{questName}";

        if (!wasAlreadyComplete)
            SoundManager.Play(SoundId.QuestComplete);

        if (newBadges != null && newBadges.Count > 0)
        {
            message += "\n\nBadge unlocked!";
            for (int i = 0; i < newBadges.Count; i++)
                message += $"\n{newBadges[i].displayName}";
            SoundManager.Play(SoundId.BadgeUnlock);
        }

        float duration = (newBadges != null && newBadges.Count > 0) ? 4.5f : 3f;
        ShowToast(message, duration);
        OnQuestsChanged?.Invoke();
        RefreshProgressLabel();
    }

    public void NotifyEnteredRadius(QuestDefinition quest)
    {
        ShowToast($"You are near {quest.displayName}.\nStart AR is now available.");
        OnProximityChanged?.Invoke(quest, true);
    }

    public void ShowToast(string message, float? durationSeconds = null)
    {
        if (toastView == null || string.IsNullOrEmpty(message))
            return;

        UI_Manager ui = FindFirstObjectByType<UI_Manager>();
        if (ui != null && ui.GameCanvas != null && toastView.transform.parent != ui.GameCanvas.transform)
            toastView.transform.SetParent(ui.GameCanvas.transform, false);

        toastView.Show(message);
        toastTimer = durationSeconds ?? toastSeconds;
    }

    void HideToastIfNeeded()
    {
        if (toastView != null)
            toastView.Hide();
    }

    public void RefreshProgressLabel()
    {
        int total = Quests != null ? Quests.Count : 0;
        int done = QuestProgressService.Instance != null ? QuestProgressService.Instance.CompletedCount : 0;

        if (progressLabel != null)
            progressLabel.text = $"{done} / {total} Locations Explored";
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
