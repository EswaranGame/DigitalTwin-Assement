using UnityEngine;

public class ObjectMouseRotation : MonoBehaviour
{
    // ==========================================
    // ROTATION MODE
    // ==========================================

    [Header("Rotation Mode")]
    public bool enableContinuousRotation = false;
    public bool invertRotationDirection = false;

    // ==========================================
    // STEP ROTATION
    // ==========================================

    [Header("Step Rotation")]
    public float rotationStep = 90f;
    public float minimumSwipeDistance = 20f;
    public float stepRotationSmoothness = 8f;

    // ==========================================
    // CONTINUOUS ROTATION
    // ==========================================

    [Header("Continuous Rotation")]
    public float continuousRotationSpeed = 5f;
    public float continuousTiltSpeed = 5f;
    public float continuousSmoothness = 12f;

    // ==========================================
    // HORIZONTAL ROTATION LIMITS
    // ==========================================

    [Header("Horizontal Rotation Limits")]
    public float minRotationY = -360f;
    public float maxRotationY = 360f;

    // ==========================================
    // VERTICAL TILT LIMITS
    // ==========================================

    [Header("Vertical Tilt Limits")]
    public float minTiltX = -45f;
    public float maxTiltX = 30f;

    // ==========================================
    // DEFAULT ROTATION
    // ==========================================

    [Header("Default Rotation")]
    public Vector3 defaultRotation;

    // ==========================================
    // MOUSE SETTINGS
    // ==========================================

    [Header("Mouse Settings")]
    public bool invertMouseX = false;
    public bool invertMouseY = false;

    // ==========================================
    // ZOOM SETTINGS
    // ==========================================

    [Header("Mouse Control Lock")]
    public bool enableMouseControls = true;

    [Header("Zoom Settings")]
    public bool enableZoom = true;

    [Header("Zoom In")]
    public float zoomInSpeed = 5f;

    [Header("Zoom Out")]
    public float zoomOutSpeed = 5f;

    [Header("Zoom Limits")]
    public float minZoom = 5f;
    public float maxZoom = 10f;
    public float defaultZoom = 8f;

    [Header("Zoom Smoothness")]
    public float smoothZoomSpeed = 10f;

    [Header("Smooth Rotation")]
    public float rotationSmoothSpeed = 5f;

    private Quaternion targetRotation;

    [Header("Tilt Reset Settings")]
    public bool resetTiltWhenRotating = false;
    public float defaultTilt = 0f;
    public float tiltResetSmoothness = 5f;

    [Header("Swipe Detection")]
    public float horizontalSwipeThreshold = 50f;
    public float verticalSwipeThreshold = 50f;
    public float horizontalVerticalTolerance = 1.5f;

    // ==========================================
    // PRIVATE VARIABLES
    // ==========================================

    private bool isDragging;
    private bool isStepRotating;
    private bool horizontalRotationDetected;

    private Vector3 mouseDownPosition;
    private Vector3 lastMousePosition;

    private float currentYaw;
    private float targetYaw;

    private float currentTilt;
    private float targetTilt;

    private Quaternion baseRotation;

    private Camera mainCamera;

    private Vector3 initialCameraPosition;
    private Vector3 zoomDirection;

    private float currentZoom;
    private float targetZoom;

    // ==========================================
    // START
    // ==========================================

    private void Start()
    {
        // Save original rotation
        baseRotation = Quaternion.Euler(defaultRotation);

        currentYaw = 0f;
        targetYaw = 0f;

        currentTilt = 0f;
        targetTilt = 0f;

        transform.localRotation = baseRotation;

        // Get camera
        mainCamera = Camera.main;

        if (mainCamera != null)
        {
            initialCameraPosition = mainCamera.transform.position;
            zoomDirection = mainCamera.transform.forward;

            currentZoom = defaultZoom;
            targetZoom = defaultZoom;
        }
        else
        {
            Debug.LogWarning("Main Camera not found!");
        }
    }

    // ==========================================
    // MOUSE / TILT / ROTATION / SCROLL CONTROL
    // ==========================================

    public void SetMouseControl(bool state)
    {
        enableMouseControls = state;

        if (!state)
        {
            isDragging = false;
            isStepRotating = false;
            horizontalRotationDetected = false;
        }
    }

    // ==========================================
    // UPDATE
    // ==========================================

    private void Update()
    {
        if (!enableMouseControls)
            return;

        HandleMouseInput();
        HandleRotation();
        HandleZoom();

        if (isDragging && Input.GetMouseButtonUp(0))
        {
            ReleaseMouse();
        }
    }

    // ==========================================
    // MOUSE INPUT
    // ==========================================

    private void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (IsBuildingClicked())
            {
                isDragging = true;
                isStepRotating = false;

                mouseDownPosition = Input.mousePosition;
                lastMousePosition = Input.mousePosition;
            }
        }

        if (isDragging && Input.GetMouseButtonUp(0))
        {
            ReleaseMouse();
        }
    }

    // ==========================================
    // COLLIDER DETECTION
    // ==========================================

    private bool IsBuildingClicked()
    {
        if (mainCamera == null)
            return false;

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            return hit.transform == transform ||
                   hit.transform.IsChildOf(transform);
        }

        return false;
    }

    // ==========================================
    // RELEASE MOUSE
    // ==========================================

    private void ReleaseMouse()
    {
        if (!isDragging)
            return;

        isDragging = false;

        if (!enableContinuousRotation)
        {
            Vector3 mouseUpPosition = Input.mousePosition;

            float deltaX = mouseUpPosition.x - mouseDownPosition.x;
            float deltaY = mouseUpPosition.y - mouseDownPosition.y;

            bool isHorizontalSwipe =
                Mathf.Abs(deltaX) >= horizontalSwipeThreshold &&
                Mathf.Abs(deltaX) >
                Mathf.Abs(deltaY) * horizontalVerticalTolerance;

            if (isHorizontalSwipe)
            {
                float direction = deltaX > 0 ? 1f : -1f;

                if (invertRotationDirection)
                    direction *= -1f;

                targetYaw += direction * rotationStep;

                targetYaw = Mathf.Clamp(
                    targetYaw,
                    minRotationY,
                    maxRotationY
                );

                // Preserve current tilt
                targetTilt = currentTilt;

                isStepRotating = true;
            }
        }
    }

    // ==========================================
    // ROTATION
    // ==========================================

    private void HandleRotation()
    {
        if (isDragging)
        {
            Vector3 mousePosition = Input.mousePosition;

            float mouseX = mousePosition.x - lastMousePosition.x;
            float mouseY = mousePosition.y - lastMousePosition.y;

            lastMousePosition = mousePosition;

            if (invertMouseX)
                mouseX *= -1f;

            if (invertMouseY)
                mouseY *= -1f;

            if (invertRotationDirection)
                mouseX *= -1f;

            // Continuous horizontal rotation
            if (enableContinuousRotation)
            {
                if (Mathf.Abs(mouseX) > 0.01f)
                {
                    targetYaw += mouseX * continuousRotationSpeed * 0.01f;
                    horizontalRotationDetected = true;
                }
            }

            // Vertical tilt
            targetTilt -= mouseY * continuousTiltSpeed * 0.01f;

            targetTilt = Mathf.Clamp(
                targetTilt,
                minTiltX,
                maxTiltX
            );

            // Clamp only step rotation, not continuous rotation
            if (!enableContinuousRotation)
            {
                targetYaw = Mathf.Clamp(
                    targetYaw,
                    minRotationY,
                    maxRotationY
                );
            }
        }

        // Smooth rotation
        float smoothSpeed = enableContinuousRotation
            ? continuousSmoothness
            : stepRotationSmoothness;

        currentYaw = Mathf.LerpAngle(
            currentYaw,
            targetYaw,
            smoothSpeed * Time.deltaTime
        );

        currentTilt = Mathf.Lerp(
            currentTilt,
            targetTilt,
            smoothSpeed * Time.deltaTime
        );

        // Complete step rotation
        if (!enableContinuousRotation && isStepRotating)
        {
            if (Mathf.Abs(Mathf.DeltaAngle(currentYaw, targetYaw)) < 0.05f)
            {
                currentYaw = targetYaw;
                isStepRotating = false;
            }
        }

        // Horizontal rotation
        Quaternion yawRotation = Quaternion.AngleAxis(
            currentYaw,
            Vector3.up
        );

        // Tilt orientations for each view
        Quaternion frontTilt = Quaternion.AngleAxis(currentTilt, Vector3.right);
        Quaternion rightTilt = Quaternion.AngleAxis(currentTilt, Vector3.forward);
        Quaternion backTilt = Quaternion.AngleAxis(-currentTilt, Vector3.right);
        Quaternion leftTilt = Quaternion.AngleAxis(-currentTilt, Vector3.forward);

        // Repeat view calculation every 360 degrees
        float normalizedYaw = Mathf.Repeat(currentYaw, 360f);

        int viewIndex = Mathf.FloorToInt(normalizedYaw / 90f);

        float blend = (normalizedYaw % 90f) / 90f;

        Quaternion firstTilt;
        Quaternion secondTilt;

        switch (viewIndex)
        {
            case 0:
                firstTilt = frontTilt;
                secondTilt = rightTilt;
                break;

            case 1:
                firstTilt = rightTilt;
                secondTilt = backTilt;
                break;

            case 2:
                firstTilt = backTilt;
                secondTilt = leftTilt;
                break;

            default:
                firstTilt = leftTilt;
                secondTilt = frontTilt;
                break;
        }

        // Smooth tilt-axis transition
        Quaternion smoothTilt = Quaternion.Slerp(
            firstTilt,
            secondTilt,
            blend
        );

        // Final rotation
        transform.localRotation =
            baseRotation * yawRotation * smoothTilt;
    }

    // ==========================================
    // ZOOM
    // ==========================================

    private void HandleZoom()
    {
        if (!enableZoom || mainCamera == null)
            return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");

        // Zoom In
        if (scroll > 0f)
        {
            targetZoom -= scroll * zoomInSpeed;
        }

        // Zoom Out
        else if (scroll < 0f)
        {
            targetZoom += Mathf.Abs(scroll) * zoomOutSpeed;
        }

        targetZoom = Mathf.Clamp(
            targetZoom,
            minZoom,
            maxZoom
        );

        currentZoom = Mathf.Lerp(
            currentZoom,
            targetZoom,
            smoothZoomSpeed * Time.deltaTime
        );

        mainCamera.transform.position =
            initialCameraPosition -
            zoomDirection * (currentZoom - defaultZoom);
    }

    private void RotateHorizontal(float rotationDirection)
    {
        float savedTiltAngle = currentTilt;

        targetYaw += rotationDirection * rotationStep;

        currentTilt = savedTiltAngle;
        targetTilt = savedTiltAngle;
    }

    // ==========================================
    // RESET ROTATION
    // ==========================================

    public void ResetRotation()
    {
        targetYaw = 0f;
        targetTilt = 0f;

        isStepRotating = true;
    }

    // ==========================================
    // RESET ZOOM
    // ==========================================

    public void ResetZoom()
    {
        targetZoom = defaultZoom;
    }

    // ==========================================
    // RESET EVERYTHING (smooth)
    // ==========================================

    public void ResetAll()
    {
        isDragging = false;

        ResetRotation();
        ResetZoom();
    }

    // ==========================================
    // NEW: RESET INSTANTLY (snap to start state)
    // ==========================================

    public void ResetInstant()
    {
        isDragging = false;
        isStepRotating = false;

        currentYaw = targetYaw = 0f;
        currentTilt = targetTilt = 0f;
        transform.localRotation = baseRotation;

        currentZoom = targetZoom = defaultZoom;

        if (mainCamera != null)
            mainCamera.transform.position = initialCameraPosition;
    }

    // ==========================================
    // NEW: TRUE WHEN SMOOTH RESET IS FINISHED
    // ==========================================

    public bool IsAtDefault()
    {
        return Mathf.Abs(Mathf.DeltaAngle(currentYaw, 0f)) < 0.1f &&
               Mathf.Abs(currentTilt) < 0.1f &&
               Mathf.Abs(currentZoom - defaultZoom) < 0.01f;
    }

    // ==========================================
    // NEW: TELL THE SCRIPT WHICH CAMERA IS ACTIVE
    // ==========================================

    public void SetCamera(Camera cam)
    {
        if (cam == null)
            return;

        mainCamera = cam;
        initialCameraPosition = cam.transform.position;
        zoomDirection = cam.transform.forward;

        currentZoom = targetZoom = defaultZoom;
    }
}