
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class ButtonSelectionController : MonoBehaviour
{
    [System.Serializable]
    public class ButtonData
    {
        public Button button;
        public Image buttonImage;
        public Sprite defaultImage;
        public Sprite selectedImage;
    }

    [Header("Buttons")]
    public ButtonData[] buttons;

    [Header("Bounce Effect")]
    public float bounceDuration = 0.25f;
    public float bounceScale = 1.15f;

    private int selectedButtonIndex = -1;

    private void Start()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;

            buttons[i].button.onClick.AddListener(
                () => SelectButton(index)
            );

            buttons[i].button.interactable = true;
            buttons[i].buttonImage.sprite = buttons[i].defaultImage;
        }
    }

    private void SelectButton(int index)
    {
        if (index < 0 || index >= buttons.Length)
            return;

        // Bounce only the clicked button
        Transform clickedTransform = buttons[index].button.transform;

        clickedTransform.DOKill();
        clickedTransform.localScale = Vector3.one;

        clickedTransform.DOPunchScale(
            Vector3.one * (bounceScale - 1f),
            bounceDuration,
            1,
            0.5f
        );

        // Update button images without animating other buttons
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].buttonImage.sprite =
                (i == index)
                ? buttons[i].selectedImage
                : buttons[i].defaultImage;

            // Keep every button enabled
            buttons[i].button.interactable = true;
        }

        selectedButtonIndex = index;
    }

    private void OnDestroy()
    {
        foreach (ButtonData item in buttons)
        {
            if (item.button != null)
                item.button.transform.DOKill();
        }
    }
}
