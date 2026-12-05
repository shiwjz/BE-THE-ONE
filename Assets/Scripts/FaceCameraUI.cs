using UnityEngine;

public class FaceCameraUI : MonoBehaviour
{
    [SerializeField] private Transform targetCamera; // OVRCameraRig > TrackingSpace > CenterEyeAnchor
    [SerializeField] private bool lockZRotation = true; // 화면이 옆으로 눕지 않게 수평 유지

    private void Start()
    {
        if (targetCamera == null && Camera.main != null)
        {
            targetCamera = Camera.main.transform;
        }
    }

    private void LateUpdate()
    {
        if (targetCamera == null) return;

        // Canvas 앞면(-Z)이 카메라를 향하도록 (내 위치 - 카메라 위치) 방향으로 회전
        Vector3 directionAwayFromCamera = transform.position - targetCamera.position;

        if (directionAwayFromCamera.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(directionAwayFromCamera);

            if (lockZRotation)
            {
                Vector3 euler = targetRot.eulerAngles;
                targetRot = Quaternion.Euler(euler.x, euler.y, 0f);
            }

            transform.rotation = targetRot;
        }
    }
}