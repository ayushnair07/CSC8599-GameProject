using UnityEngine;

public class QuestWorldPin : MonoBehaviour
{
    public QuestDefinition Quest { get; private set; }

    Renderer pinRenderer;
    Color availableColour = Color.black;
    Color completedColour = new Color(0.15f, 0.7f, 0.25f, 1f);

    public void Bind(QuestDefinition quest, Color available, Color completed)
    {
        Quest = quest;
        availableColour = available;
        completedColour = completed;
        pinRenderer = GetComponentInChildren<Renderer>();
        RefreshVisual();
    }

    public void RefreshVisual()
    {
        if (pinRenderer == null)
            pinRenderer = GetComponentInChildren<Renderer>();

        if (pinRenderer == null || Quest == null)
            return;

        bool done = QuestManager.Instance != null && QuestManager.Instance.IsCompleted(Quest.id);
        pinRenderer.material.color = done ? completedColour : availableColour;
    }
}
