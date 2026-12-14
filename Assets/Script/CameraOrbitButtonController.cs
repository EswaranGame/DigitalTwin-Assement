
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CameraOrbitButtonController : MonoBehaviour
{
    [System.Serializable]
    public class CameraButtonSettings
    {
        public Button button;
        public CameraOrbitLeftRight cameraOrbit;
    }

    [Header("Camera Buttons")]
    [SerializeField]
    private List<CameraButtonSettings> cameraButtons =
        new List<CameraButtonSettings>();

    [Header("Exit Button")]
    [SerializeField] private Button exitButton;

    private void Start()
    {
        // Disable movement for all cameras initially
        DisableAllCameras();

        // Register button events
        for (int i = 0; i < cameraButtons.Count; i++)
        {
            int index = i;

            if (cameraButtons[i].button != null)
            {
                cameraButtons[i].button.onClick.AddListener(
                    () => SelectCamera(index)
                );
            }
        }

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitCamera);
    }

    // Enable movement for selected camera
    public void SelectCamera(int index)
    {
        if (index < 0 || index >= cameraButtons.Count)
            return;

        DisableAllCameras();

        CameraOrbitLeftRight selectedCamera =
            cameraButtons[index].cameraOrbit;

        if (selectedCamera != null)
            selectedCamera.inputEnabled = true;
    }

    // Disable movement for all cameras
    public void ExitCamera()
    {
        DisableAllCameras();
    }

    private void DisableAllCameras()
    {
        foreach (CameraButtonSettings item in cameraButtons)
        {
            if (item.cameraOrbit != null)
                item.cameraOrbit.inputEnabled = false;
        }
    }
}
