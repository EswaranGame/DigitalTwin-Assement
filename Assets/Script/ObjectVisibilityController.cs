
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectVisibilityController : MonoBehaviour
{
    [System.Serializable]
    public class ObjectSettings
    {
        [Header("Enter - Enable Objects")]
        public List<GameObject> enterEnableObjects = new List<GameObject>();

        [Header("Enter - Disable Objects")]
        public List<GameObject> enterDisableObjects = new List<GameObject>();

        [Header("Exit - Enable Objects")]
        public List<GameObject> exitEnableObjects = new List<GameObject>();

        [Header("Exit - Disable Objects")]
        public List<GameObject> exitDisableObjects = new List<GameObject>();
    }

    [Header("Object Settings")]
    [SerializeField] private ObjectSettings settings;

    [Header("Camera Popup Effects")]
    [SerializeField]
    private List<ParentChildPopupEffect> popupEffects =
        new List<ParentChildPopupEffect>();

    [Header("Camera Switcher")]
    [SerializeField] private CameraSwitcher cameraSwitcher;

    private Coroutine currentRoutine;

    private int activePopupIndex = -1;

    // ENTER SPECIFIC CAMERA
    public void Enter(int popupIndex)
    {
        if (popupIndex < 0 || popupIndex >= popupEffects.Count)
        {
            Debug.LogWarning("Invalid popup index: " + popupIndex);
            return;
        }

        if (currentRoutine != null)
            StopCoroutine(currentRoutine);

        currentRoutine = StartCoroutine(EnterRoutine(popupIndex));
    }

    private IEnumerator EnterRoutine(int popupIndex)
    {
        // Hide previously active popup if changing cameras.
        if (activePopupIndex >= 0 && activePopupIndex != popupIndex)
        {
            ParentChildPopupEffect previousPopup =
                popupEffects[activePopupIndex];

            if (previousPopup != null)
                yield return previousPopup.HideAllChildrenAndWait();
        }

        // Enter object settings.
        SetObjects(settings.enterEnableObjects, true);
        SetObjects(settings.enterDisableObjects, false);

        // Show selected camera popup.
        ParentChildPopupEffect selectedPopup = popupEffects[popupIndex];

        if (selectedPopup != null)
            yield return selectedPopup.ShowAllChildrenAndWait();

        activePopupIndex = popupIndex;

        currentRoutine = null;
    }

    // EXIT CURRENT CAMERA
    public void Exit()
    {
        if (currentRoutine != null)
            StopCoroutine(currentRoutine);

        currentRoutine = StartCoroutine(ExitRoutine());
    }

    private IEnumerator ExitRoutine()
    {
        // Hide currently active camera popup.
        if (activePopupIndex >= 0 &&
            activePopupIndex < popupEffects.Count)
        {
            ParentChildPopupEffect activePopup =
                popupEffects[activePopupIndex];

            if (activePopup != null)
                yield return activePopup.HideAllChildrenAndWait();
        }

        activePopupIndex = -1;

        // Exit object settings.
        SetObjects(settings.exitEnableObjects, true);
        SetObjects(settings.exitDisableObjects, false);

        // Switch to default camera after popup animation.
        ChangeCamera();

        currentRoutine = null;
    }

    private void SetObjects(List<GameObject> objects, bool active)
    {
        foreach (GameObject obj in objects)
        {
            if (obj != null)
                obj.SetActive(active);
        }
    }

    public void EnterNormal()
    {
        SetObjects(settings.enterEnableObjects, true);
        SetObjects(settings.enterDisableObjects, false);
    }

    public void ChangeCamera()
    {
        if (cameraSwitcher != null)
            cameraSwitcher.ReturnToDefaultCamera();
    }
}
