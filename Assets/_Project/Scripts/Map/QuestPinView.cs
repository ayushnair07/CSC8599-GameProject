using UnityEngine;
using UnityEngine.UI;

public class QuestPinView : MonoBehaviour
{
    public QuestDefinition Quest { get; private set; }

    Image image;
    Color availableColour;
    Color completedColour;

    public void Bind(QuestDefinition quest, Color available, Color completed)
    {
        Quest = quest;
        availableColour = available;
        completedColour = completed;
        image = GetComponent<Image>();
        RefreshVisual();
    }

    public void RefreshVisual()
    {
        if (image == null)
            image = GetComponent<Image>();

        if (image == null || Quest == null)
            return;

        bool done = QuestManager.Instance != null && QuestManager.Instance.IsCompleted(Quest.id);
        image.color = done ? completedColour : availableColour;
    }
}
