
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CameraSwitcher : MonoBehaviour
{
    [System.Serializable]
    public class CameraButton
    {
        public string label;
        public Button button;
        public Camera camera;
    }

    [Header("Cameras")]
    [SerializeField]
    private List<CameraButton> cameraButtons =
        new List<CameraButton>();

    [SerializeField] private int startIndex = 0;

    [Header("Factory Reset")]
    [SerializeField] private ObjectMouseRotation factory;
    [SerializeField] private bool smoothReset = true;
    [SerializeField] private float maxResetWait = 1.5f;

    private Coroutine switchRoutine;

    private int currentCameraIndex = -1;

    private void Start()
    {
        for (int i = 0; i < cameraButtons.Count; i++)
        {
            int index = i;

            if (cameraButtons[i].button != null)
            {
                cameraButtons[i].button.onClick.AddListener(
                    () => ShowCamera(index)
                );
            }
        }

        ActivateCamera(startIndex);
    }

    // SHOW SELECTED CAMERA
    public void ShowCamera(int index)
    {
        if (index < 0 || index >= cameraButtons.Count)
            return;

        if (switchRoutine != null)
            StopCoroutine(switchRoutine);

        switchRoutine = StartCoroutine(SwitchRoutine(index));
    }

    // CAMERA SWITCH ROUTINE
    private IEnumerator SwitchRoutine(int index)
    {
        if (factory != null)
        {
            if (smoothReset)
            {
                factory.ResetAll();

                float t = 0f;

                while (!factory.IsAtDefault() && t < maxResetWait)
                {
                    t += Time.deltaTime;
                    yield return null;
                }
            }

            factory.ResetInstant();
        }

        ActivateCamera(index);

        switchRoutine = null;
    }

    // ACTIVATE CAMERA
    private void ActivateCamera(int index)
    {
        if (index < 0 || index >= cameraButtons.Count)
            return;

        for (int i = 0; i < cameraButtons.Count; i++)
        {
            if (cameraButtons[i].camera != null)
            {
                cameraButtons[i].camera.gameObject.SetActive(i == index);
            }
        }

        currentCameraIndex = index;

        if (factory != null && cameraButtons[index].camera != null)
        {
            factory.SetCamera(cameraButtons[index].camera);
        }
    }

    // RETURN TO DEFAULT CAMERA
    public void ReturnToDefaultCamera()
    {
        ShowCamera(startIndex);
    }

    // GET CURRENT CAMERA INDEX
    public int GetCurrentCameraIndex()
    {
        return currentCameraIndex;
    }
}
