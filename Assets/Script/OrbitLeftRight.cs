using UnityEngine;

public class CameraOrbitLeftRight : MonoBehaviour
{
    [SerializeField] private Transform target;         // CameraTarget (building center)
    [SerializeField] private float speed = 40f;        // degrees per second
    [SerializeField] private float minAngle = -45f;    // left limit
    [SerializeField] private float maxAngle = 45f;     // right limit
    [SerializeField] private float smoothTime = 0.12f; // higher = softer
    public bool inputEnabled = true;                   // turn off in zone / CCTV views

    private Vector3 startOffset;
    private Quaternion startRotation;
    private float targetAngle, angle, velocity;

    private void Start()
    {
        startOffset = transform.position - target.position;
        startRotation = transform.rotation;
    }

    private void LateUpdate()
    {
        if (inputEnabled)
            targetAngle = Mathf.Clamp(targetAngle + GetAxis() * speed * Time.deltaTime, minAngle, maxAngle);

        angle = Mathf.SmoothDamp(angle, targetAngle, ref velocity, smoothTime);

        Quaternion rot = Quaternion.Euler(0f, angle, 0f);
        transform.position = target.position + rot * startOffset;
        transform.rotation = rot * startRotation;
    }

    private float GetAxis()
    {
        return (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
    }
}