using System.Collections.Generic;
using UnityEngine;

public class HomeDiscoverUI : MonoBehaviour
{
    [Header("Scene UI")]
    [SerializeField] private Transform listContent;
    [SerializeField] private NearbyQuestCardView cardPrefab;
    [SerializeField] private ARPopupController questPopup;
    [SerializeField] private int maxCards = 12;

    readonly List<GameObject> spawnedCards = new List<GameObject>();

    void OnEnable()
    {
        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged += RefreshList;

        RefreshList();
    }

    void OnDisable()
    {
        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.OnProgressChanged -= RefreshList;
    }

    public void RefreshList()
    {
        ClearCards();

        if (listContent == null || cardPrefab == null)
        {
            Debug.LogWarning("[HomeDiscoverUI] Assign listContent and cardPrefab in the Inspector.");
            return;
        }

        if (QuestManager.Instance == null || QuestManager.Instance.Quests == null)
            return;

        float lat = GPSManager.Instance != null ? GPSManager.Instance.CurrentLatitude : 54.9783f;
        float lng = GPSManager.Instance != null ? GPSManager.Instance.CurrentLongitude : -1.6178f;

        var sorted = new List<QuestDefinition>(QuestManager.Instance.Quests);
        sorted.Sort((a, b) =>
            QuestManager.Instance.GetDistanceMetres(a, lat, lng)
                .CompareTo(QuestManager.Instance.GetDistanceMetres(b, lat, lng)));

        int count = Mathf.Min(maxCards, sorted.Count);
        for (int i = 0; i < count; i++)
        {
            QuestDefinition quest = sorted[i];
            float distance = QuestManager.Instance.GetDistanceMetres(quest, lat, lng);
            bool completed = QuestManager.Instance.IsCompleted(quest.id);

            NearbyQuestCardView card = Instantiate(cardPrefab, listContent);
            card.gameObject.SetActive(true);
            card.Bind(quest, distance, completed, OnCardViewClicked);
            spawnedCards.Add(card.gameObject);
        }
    }

    void OnCardViewClicked(QuestDefinition quest)
    {
        if (questPopup == null)
            questPopup = FindFirstObjectByType<ARPopupController>();

        float pLat = GPSManager.Instance != null ? GPSManager.Instance.CurrentLatitude : 54.9783f;
        float pLng = GPSManager.Instance != null ? GPSManager.Instance.CurrentLongitude : -1.6178f;
        if (questPopup != null)
            questPopup.ShowQuest(quest, pLat, pLng);
    }

    void ClearCards()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
                Destroy(spawnedCards[i]);
        }

        spawnedCards.Clear();

        if (listContent == null)
            return;

        for (int i = listContent.childCount - 1; i >= 0; i--)
            Destroy(listContent.GetChild(i).gameObject);
    }
}
