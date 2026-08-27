using System.Collections;
using UnityEngine;

public sealed class IntroSequence : MonoBehaviour
{
    [System.Serializable]
    public struct IntroShot
    {
        public Transform startPoint;

        public Transform endPoint;

        [Min(0.01f)]
        public float duration;
    }

    [Header("Camera")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private ThirdPersonCamera followCamera;

    [Header("Waypoints")]
    [SerializeField] private IntroShot[] shots;

    [Header("Blend kết thúc")]
    [SerializeField, Min(0.01f)] private float finalBlendDuration = 2f;

    [Header("Tự động")]
    [SerializeField] private bool autoPlayOnStart = true;

    public event System.Action OnIntroFinished;

    private void Start()
    {
        if (autoPlayOnStart)
        {
            PlayIntro();
        }
    }

    public void PlayIntro()
    {
        Camera camera = ResolveCamera();
        if (camera == null)
        {
            FinishIntro();
            return;
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.HideStartUI();
        }

        StartCoroutine(IntroRoutine(camera));
    }

    private Camera ResolveCamera()
    {
        return targetCamera != null ? targetCamera : Camera.main;
    }

    private IEnumerator IntroRoutine(Camera camera)
    {
        if (followCamera != null)
        {
            followCamera.SetFollowActive(false);
        }

        if (shots != null)
        {
            for (int i = 0; i < shots.Length; i++)
            {
                IntroShot shot = shots[i];
                bool isLastShot = i == shots.Length - 1;

                if (shot.startPoint != null)
                {
                    camera.transform.SetPositionAndRotation(shot.startPoint.position, shot.startPoint.rotation);
                }

                if (isLastShot && shot.endPoint == null && followCamera != null)
                {
                    yield return BlendToFollowRoutine(camera, finalBlendDuration);
                    followCamera.SetFollowActive(true);
                    FinishIntro();
                    yield break;
                }

                if (shot.startPoint != null && shot.endPoint != null)
                {
                    yield return MoveRoutine(camera, shot.startPoint, shot.endPoint, shot.duration);
                }
            }
        }

        if (followCamera != null)
        {
            followCamera.SetFollowActive(true);
        }

        FinishIntro();
    }

    private IEnumerator MoveRoutine(Camera camera, Transform start, Transform end, float duration)
    {
        Vector3 startPos = start.position;
        Quaternion startRot = start.rotation;
        Vector3 endPos = end.position;
        Quaternion endRot = end.rotation;

        if (duration <= 0f)
        {
            camera.transform.SetPositionAndRotation(endPos, endRot);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            camera.transform.SetPositionAndRotation(
                Vector3.Lerp(startPos, endPos, t),
                Quaternion.Slerp(startRot, endRot, t));
            yield return null;
        }

        camera.transform.SetPositionAndRotation(endPos, endRot);
    }

    private IEnumerator BlendToFollowRoutine(Camera camera, float duration)
    {
        Vector3 startPos = camera.transform.position;
        Quaternion startRot = camera.transform.rotation;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            followCamera.GetDesiredPose(out Vector3 desiredPos, out Quaternion desiredRot);
            camera.transform.SetPositionAndRotation(
                Vector3.Lerp(startPos, desiredPos, t),
                Quaternion.Slerp(startRot, desiredRot, t));
            yield return null;
        }

        followCamera.GetDesiredPose(out Vector3 finalPos, out Quaternion finalRot);
        camera.transform.SetPositionAndRotation(finalPos, finalRot);
    }

    private void FinishIntro()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowStartUI();
        }

        OnIntroFinished?.Invoke();
    }
}
