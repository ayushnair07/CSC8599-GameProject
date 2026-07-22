using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestToastView : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Image background;

    void Awake()
    {
        if (root == null)
            root = gameObject;
        Hide();
    }

    public void Show(string message)
    {
        if (messageText != null)
            messageText.text = message ?? "";

        if (root != null)
            root.SetActive(true);

        transform.SetAsLastSibling();
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }
}
