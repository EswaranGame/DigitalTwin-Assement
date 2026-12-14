
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ButtonInteractionController : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button button1;
    [SerializeField] private Button button2;

    public void HomePress()
    {
        button2.interactable = false;
    }

    public void InterioPress()
    {
        button1.interactable = false;
    }

    public void OpenRoofCompleted()
    {
        button2.interactable = true;
    }

    public void CloseRoofCompleted()
    {
        button1.interactable = true;
    }
}

