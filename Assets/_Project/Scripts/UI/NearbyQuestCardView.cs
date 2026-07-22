using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NearbyQuestCardView : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Image thumbnail;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button viewButton;
    [SerializeField] private TMP_Text viewButtonLabel;
    public Color availableColor;
    public Color completedColor;

    QuestDefinition boundQuest;
    System.Action<QuestDefinition> onView;

    void Awake()
    {
        if (viewButton != null)
        {
            viewButton.onClick.RemoveListener(HandleView);
            viewButton.onClick.AddListener(HandleView);
        }
    }

    public void Bind(QuestDefinition quest, float distanceMetres, bool completed, System.Action<QuestDefinition> onViewClicked)
    {
        boundQuest = quest;
        onView = onViewClicked;

        if (nameText != null)
            nameText.text = quest != null ? quest.displayName : "";

        if (distanceText != null)
        {
            distanceText.text = distanceMetres < 1000f
                ? $"{distanceMetres:0} metres away"
                : $"{distanceMetres / 1000f:0.00} km away";
        }

        if (statusText != null)
            statusText.text = completed ? "Completed" : "Available";

        if (background != null)
            background.color = completed ? completedColor : availableColor;

        if (thumbnail != null)
        {
            thumbnail.sprite = quest != null ? quest.refImage : null;
            thumbnail.enabled = thumbnail.sprite != null;
            thumbnail.preserveAspect = true;
        }

        if (viewButtonLabel != null)
            viewButtonLabel.text = "View Quest";
    }

    void HandleView()
    {
        if (boundQuest == null)
            return;

        SoundManager.Play(SoundId.ButtonPress);
        onView?.Invoke(boundQuest);
    }
}
