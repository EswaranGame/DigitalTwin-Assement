
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class CCTVEnabler : MonoBehaviour
{
    [System.Serializable]
    public class CCTVButton
    {
        public Button button;
        public GameObject targetObject;

        [Header("Button - Enable Objects")]
        public List<GameObject> enableObjects = new List<GameObject>();

        [Header("Button - Disable Objects")]
        public List<GameObject> disableObjects = new List<GameObject>();
    }

    [Header("CCTV Buttons and Objects")]
    [SerializeField]
    private List<CCTVButton> cctvButtons = new List<CCTVButton>();

    [Header("Default CCTV")]
    [SerializeField] private int defaultIndex = 0;

    [Header("Exit Button")]
    [SerializeField] private Button exitButton;

    [Header("Exit - Enable Objects")]
    [SerializeField]
    private List<GameObject> exitEnableObjects = new List<GameObject>();

    [Header("Exit - Disable Objects")]
    [SerializeField]
    private List<GameObject> exitDisableObjects = new List<GameObject>();

    private void Start()
    {
        for (int i = 0; i < cctvButtons.Count; i++)
        {
            int index = i;

            if (cctvButtons[i].button != null)
            {
                cctvButtons[i].button.onClick.AddListener(
                    () => EnableCCTV(index)
                );
            }
        }

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(ExitCCTV);
        }

        EnableCCTV(defaultIndex);
    }

    public void EnableCCTV(int index)
    {
        if (index < 0 || index >= cctvButtons.Count)
            return;

        // Switch CCTV target objects
        for (int i = 0; i < cctvButtons.Count; i++)
        {
            if (cctvButtons[i].targetObject != null)
            {
                cctvButtons[i].targetObject.SetActive(i == index);
            }
        }

        CCTVButton selected = cctvButtons[index];

        // Apply selected button's object settings
        SetObjectsActive(selected.disableObjects, false);
        SetObjectsActive(selected.enableObjects, true);
    }

    public void ExitCCTV()
    {
        // Disable all CCTV target objects
        foreach (CCTVButton cctv in cctvButtons)
        {
            if (cctv.targetObject != null)
                cctv.targetObject.SetActive(false);
        }

        // Apply Exit object settings
        SetObjectsActive(exitDisableObjects, false);
        SetObjectsActive(exitEnableObjects, true);
    }

    private void SetObjectsActive(List<GameObject> objects, bool state)
    {
        foreach (GameObject obj in objects)
        {
            if (obj != null)
                obj.SetActive(state);
        }
    }

    public ObjectMouseRotation objectRotation;

    public void LockRotation()
    {
        objectRotation.SetMouseControl(false);
    }

    public void UnlockRotation()
    {
        objectRotation.SetMouseControl(true);
    }
}
