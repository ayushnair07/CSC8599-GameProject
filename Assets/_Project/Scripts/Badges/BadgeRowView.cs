using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BadgeRowView : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private Color unlockedBackground = new Color(1f, 0.95f, 0.75f, 1f);
    [SerializeField] private Color lockedBackground = new Color(0.9f, 0.9f, 0.9f, 1f);
    [SerializeField] private Color unlockedText = Color.black;
    [SerializeField] private Color lockedText = new Color(0.4f, 0.4f, 0.4f, 1f);

    public void Bind(BadgeDefinition badge, bool unlocked)
    {
        if (badge == null)
            return;

        if (titleText != null)
        {
            titleText.text = unlocked ? badge.displayName : badge.displayName;
            titleText.color = unlocked ? unlockedText : lockedText;
        }

        if (detailText != null)
        {
            detailText.text = unlocked ? badge.description : badge.requirementText;
            detailText.color = unlocked ? unlockedText : lockedText;
        }

        if (background != null)
            background.color = unlocked ? unlockedBackground : lockedBackground;

        if (icon != null)
            icon.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.35f);
    }
}
