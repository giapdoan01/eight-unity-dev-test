using UnityEngine;

public sealed class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private CameraSwipeArea swipeArea;
    [SerializeField] private float followDistance = 6f;
    [SerializeField] private float height = 3f;
    [SerializeField] private float positionSmoothSpeed = 10f;
    [SerializeField] private float rotationSmoothSpeed = 12f;
    [SerializeField] private float swipeSensitivity = 0.12f;
    [SerializeField] private float pitch = 20f;
    [SerializeField] private float minPitch = 5f;
    [SerializeField] private float maxPitch = 55f;

    private float yaw;
    private bool yawInitialized;
    private bool followActive = true;

    /// <summary>
    /// Tạm tắt/bật follow. Dùng khi Intro tự điều khiển camera, sau đó trả quyền về đây.
    /// </summary>
    public void SetFollowActive(bool active)
    {
        followActive = active;
    }

    /// <summary>
    /// Trả về vị trí + hướng mà camera follow đang muốn nhắm tới tại frame hiện tại.
    /// </summary>
    public void GetDesiredPose(out Vector3 position, out Quaternion rotation)
    {
        if (!yawInitialized && target != null)
        {
            yaw = target.eulerAngles.y;
            yawInitialized = true;
        }

        Vector3 pivot = target != null ? target.position : transform.position;
        Vector3 lookTarget = pivot + Vector3.up * (height * 0.5f);

        Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
        position = pivot + Vector3.up * height - orbitRotation * Vector3.forward * followDistance;

        Vector3 lookDirection = lookTarget - position;
        rotation = lookDirection.sqrMagnitude > 0f
            ? Quaternion.LookRotation(lookDirection, Vector3.up)
            : transform.rotation;
    }

    private void Start()
    {
        if (target != null)
        {
            yaw = target.eulerAngles.y;
            yawInitialized = true;
        }
    }

    private void LateUpdate()
    {
        Vector2 lookInput = swipeArea == null ? Vector2.zero : swipeArea.ConsumeDelta();
        yaw += lookInput.x * swipeSensitivity;
        pitch = Mathf.Clamp(pitch - lookInput.y * swipeSensitivity, minPitch, maxPitch);

        if (!followActive || target == null)
        {
            return;
        }

        GetDesiredPose(out Vector3 desiredPosition, out Quaternion desiredRotation);

        float positionLerp = 1f - Mathf.Exp(-positionSmoothSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, positionLerp);

        float rotationLerp = 1f - Mathf.Exp(-rotationSmoothSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationLerp);
    }
}
