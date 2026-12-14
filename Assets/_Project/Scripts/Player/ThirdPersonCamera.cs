using UnityEngine;

namespace TuTien
{
    /// <summary>Camera góc nhìn thứ ba khi nhập vai, chuyển sang top-down khi quản lý môn phái.</summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public static ThirdPersonCamera Instance { get; private set; }
        public Transform target;
        public bool topDown;
        /// <summary>Chế độ nhìn chính diện khi chọn nhân vật.</summary>
        public bool preview;
        readonly RaycastHit[] blockers = new RaycastHit[16];
        public float distance = 9f, pitch = 35f, yaw = 0f, topDownHeight = 45f;

        void Awake() { Instance = this; }

        public void ToggleMode() { topDown = !topDown; }

        Vector3 previewPos; Quaternion previewRot;

        public void SetPreview(bool on)
        {
            preview = on;
            if (!on || target == null) return;
            previewRot = Quaternion.LookRotation(-target.forward);
            previewPos = target.position + Vector3.up * 1.1f + target.forward * 3.8f - previewRot * Vector3.right * 1.2f;
        }

        void HandleInput(float dt)
        {
            if (Input.GetKey(KeyCode.Q)) yaw -= 90f * dt;
            if (Input.GetKey(KeyCode.E)) yaw += 90f * dt;
            if (Input.GetKeyDown(KeyCode.Tab)) ToggleMode();
            if (Input.GetMouseButton(1)) { yaw += Input.GetAxis("Mouse X") * 3f; pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2f, 10f, 70f); }
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (topDown) topDownHeight = Mathf.Clamp(topDownHeight - scroll * 30f, 15f, 90f);
            else distance = Mathf.Clamp(distance - scroll * 8f, 4f, 20f);
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Moved && t.position.x > Screen.width * 0.5f && t.position.y > Screen.height * 0.3f)
                    yaw += t.deltaPosition.x * 0.2f;
            }
        }

        /// <summary>Kéo camera lại gần khi có vật cản giữa nó và nhân vật.</summary>
        float ClearDistance(Vector3 focus, Vector3 dir)
        {
            float best = distance;
            int n = Physics.SphereCastNonAlloc(focus, 0.25f, dir, blockers, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (blockers[i].distance <= 0f || Ground.IsActor(blockers[i].collider)) continue;
                best = Mathf.Min(best, blockers[i].distance);
            }
            return Mathf.Max(1.2f, best);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;
            Vector3 wantPos; Quaternion wantRot;
            // Khi chọn nhân vật camera đứng yên, người chơi xoay model để xem mọi phía
            if (preview) { transform.position = previewPos; transform.rotation = previewRot; return; }

            if (!PlayerController.InputLocked) HandleInput(dt);

            Vector3 focus = target.position + Vector3.up * 1.5f;
            if (topDown)
            {
                wantPos = focus + new Vector3(0, topDownHeight, -topDownHeight * 0.25f);
                wantRot = Quaternion.Euler(78f, 0f, 0f);
            }
            else
            {
                wantRot = Quaternion.Euler(pitch, yaw, 0f);
                Vector3 back = -(wantRot * Vector3.forward);
                wantPos = focus + back * ClearDistance(focus, back);
            }
            transform.position = Vector3.Lerp(transform.position, wantPos, 8f * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, wantRot, 8f * dt);
        }
    }
}
