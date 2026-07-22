using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TabButton : MonoBehaviour
{
    [Header("References")]
    public Image icon;
    public TMP_Text label;

    [Header("Colours")]
    public Color activeColour = Color.black;
    public Color inactiveColour = Color.grey;

    public void SetActiveState(bool active)
    {
        Color colour = active ? activeColour : inactiveColour;

        if (icon != null)
            icon.color = colour;

        if (label != null)
            label.color = colour;
    }
}