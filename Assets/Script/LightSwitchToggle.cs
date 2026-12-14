using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LightSwitchToggle : MonoBehaviour
{
    [Header("Switch Text")]
    [SerializeField] private GameObject onText;
    [SerializeField] private GameObject offText;

    [Header("Sequence Settings")]
    [SerializeField] private float popupStaggerDelay = 0.15f;
    [Tooltip("ON: popups show in reverse of the hide order (mirror of OFF)")]
    [SerializeField] private bool showInReverseOrder = true;

    [Header("Light Object")]
    [SerializeField] private GameObject targetObject;

    [Header("Popup List")]
    [SerializeField]
    private List<WorldSpaceUIBillboard> popupList =
        new List<WorldSpaceUIBillboard>();

    public List<GameObject> gameObjects = new List<GameObject>();

    private bool isOn = false;
    private bool isTransitioning = false;

    private void Start()
    {
        isOn = false;
        SetTexts(false);

        if (targetObject != null)
            targetObject.SetActive(false);
    }

    public void DisableAllObjects()
    {
        foreach (GameObject obj in gameObjects)
        {
            if (obj != null)
                obj.SetActive(false);
        }
    }

    public void TurnOffLightsOnly()
    {
        if (isTransitioning || !isOn)
            return;

        isOn = false;
        StartCoroutine(SwitchSequence(false));
    }

    private IEnumerator SwitchSequence(bool turnOn)
    {
        isTransitioning = true;

        // Text changes immediately on button press
        SetTexts(turnOn);

        if (turnOn)
        {
            // 1. Light ON
            if (targetObject != null)
                targetObject.SetActive(true);

            // 2. Popups start right away, one by one
            WorldSpaceUIBillboard last = null;
            for (int n = 0; n < popupList.Count; n++)
            {
                int i = showInReverseOrder ? popupList.Count - 1 - n : n;
                WorldSpaceUIBillboard popup = popupList[i];
                if (popup == null) continue;

                popup.ShowPopup();
                last = popup;
                yield return new WaitForSeconds(popupStaggerDelay);
            }

            // 3. Wait for the last popup to finish (only blocks repeat clicks)
            if (last != null)
                yield return new WaitForSeconds(last.popupDuration);
        }
        else
        {
            // 1. Hide popups one by one
            WorldSpaceUIBillboard last = null;
            foreach (WorldSpaceUIBillboard popup in popupList)
            {
                if (popup == null) continue;

                popup.HidePopup();
                last = popup;
                yield return new WaitForSeconds(popupStaggerDelay);
            }

            // 2. Wait for the last popup to finish hiding
            if (last != null)
                yield return new WaitForSeconds(last.popupDuration);

            // 3. Light OFF after all popups are hidden
            if (targetObject != null)
                targetObject.SetActive(false);
        }

        isTransitioning = false;
    }

    private void SetTexts(bool on)
    {
        if (onText != null) onText.SetActive(on);
        if (offText != null) offText.SetActive(!on);
    }

    // HOME BUTTON - LIGHT OFF + POPUPS HIDE
    public void HomeButton()
    {
        if (isTransitioning)
            return;

        if (isOn)
        {
            isOn = false;

            // Change text
            SetTexts(false);

            // Disable light immediately
            if (targetObject != null)
                targetObject.SetActive(false);

            DisableAllObjects();

            // Hide popups independently
            StartCoroutine(HidePopupsOnly());
        }
    }
    private IEnumerator HidePopupsOnly()
    {
        foreach (WorldSpaceUIBillboard popup in popupList)
        {
            if (popup == null) continue;

            popup.HidePopup();

            yield return new WaitForSeconds(popupStaggerDelay);
        }

        //yield return new WaitForSeconds(1f);
    }

    public void ToggleSwitch()
    {
        if (isTransitioning)
            return;

        isOn = !isOn;
        StartCoroutine(SwitchSequence(isOn));
    }

}