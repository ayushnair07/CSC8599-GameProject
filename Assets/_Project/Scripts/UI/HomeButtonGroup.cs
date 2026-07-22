using UnityEngine;

public class TabButtonGroup : MonoBehaviour
{
    public TabButton[] buttons;

    private int currentIndex = -1;

    private void Start()
    {
        if (buttons.Length > 0)
            SelectButton(0);
    }

    public void SelectButton(int index)
    {
        if (index == currentIndex)
            return;

        currentIndex = index;

        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].SetActiveState(i == index);
        }
    }
}