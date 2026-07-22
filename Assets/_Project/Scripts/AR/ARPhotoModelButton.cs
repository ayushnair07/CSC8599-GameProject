using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ARPhotoModelButton : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Image icon;
    [SerializeField] TMP_Text label;
    [SerializeField] GameObject selectionHighlight;

    public Button Button => button != null ? button : (button = GetComponent<Button>());

    public void SetContent(string displayName, Sprite thumbnail)
    {
        if (label != null)
            label.text = displayName;

        if (icon != null)
        {
            icon.sprite = thumbnail;
            icon.preserveAspect = true;
            icon.enabled = thumbnail != null;
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectionHighlight != null)
            selectionHighlight.SetActive(selected);
    }
}
