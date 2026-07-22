using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileUI : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private TMP_Text nameText;

    [Header("Stats")]
    [SerializeField] private TMP_Text locationsText;
    [SerializeField] private TMP_Text photosText;
    [SerializeField] private TMP_Text badgesText;

    [Header("Badges")]
    [SerializeField] private Transform badgeListContent;
    [SerializeField] private BadgeRowView badgeRowPrefab;

    [Header("Actions")]
    [SerializeField] private Button logoutButton;

    void Awake()
    {
        if (logoutButton != null)
        {
            logoutButton.onClick.RemoveListener(OnLogoutClicked);
            logoutButton.onClick.AddListener(OnLogoutClicked);
        }
    }

    void OnEnable()
    {
        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged += Refresh;

        if (BadgeService.Instance != null)
            BadgeService.Instance.OnBadgesChanged += Refresh;

        Refresh();
    }

    void OnDisable()
    {
        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged -= Refresh;

        if (BadgeService.Instance != null)
            BadgeService.Instance.OnBadgesChanged -= Refresh;
    }

    public void Refresh()
    {
        PlayerProfile profile = PlayerProfileService.Instance != null
            ? PlayerProfileService.Instance.CurrentProfile
            : null;

        string displayName = profile != null && !string.IsNullOrEmpty(profile.displayName)
            ? profile.displayName
            : FirebaseAuthManager.Instance != null ? FirebaseAuthManager.Instance.DisplayName : "Explorer";

        string email = profile != null && !string.IsNullOrEmpty(profile.email)
            ? profile.email
            : FirebaseAuthManager.Instance != null ? FirebaseAuthManager.Instance.Email : "";

        if (nameText != null)
            nameText.text = "Hi! "+ displayName;

        int totalQuests = QuestManager.Instance != null && QuestManager.Instance.Quests != null
            ? QuestManager.Instance.Quests.Count
            : 23;
        int done = QuestProgressService.Instance != null ? QuestProgressService.Instance.CompletedCount : 0;
        int photos = QuestProgressService.Instance != null ? QuestProgressService.Instance.PhotosTaken : 0;
        int badgeDone = BadgeService.Instance != null ? BadgeService.Instance.UnlockedCount : 0;
        int badgeTotal = BadgeService.Instance != null ? BadgeService.Instance.TotalCount : BadgeCatalog.TotalCount;

        if (locationsText != null)
            locationsText.text = $"{done} / {totalQuests}";
        if (photosText != null)
            photosText.text = photos.ToString();
        if (badgesText != null)
            badgesText.text = $"{badgeDone} / {badgeTotal}";

        RebuildBadges();
    }

    void RebuildBadges()
    {
        if (badgeListContent == null || badgeRowPrefab == null)
            return;

        for (int i = badgeListContent.childCount - 1; i >= 0; i--)
            Destroy(badgeListContent.GetChild(i).gameObject);

        foreach (BadgeDefinition badge in BadgeCatalog.All)
        {
            bool unlocked = BadgeService.Instance != null && BadgeService.Instance.IsUnlocked(badge.id);
            BadgeRowView row = Instantiate(badgeRowPrefab, badgeListContent);
            row.gameObject.SetActive(true);
            row.Bind(badge, unlocked);
        }
    }

    void OnLogoutClicked()
    {
        Debug.Log("[Profile] Logout pressed.");
        SoundManager.Play(SoundId.ButtonPress);
        if (FirebaseAuthManager.Instance != null)
            FirebaseAuthManager.Instance.SignOut();
        else
            Debug.LogError("[Profile] FirebaseAuthManager missing — cannot sign out.");
    }
}
