using UnityEngine;

namespace Lime730.PSXSkyboxes
{
    /// <summary>Demo fly camera. Right mouse + mouse: look, WASD / Q E: move, Shift: fast.</summary>
    public class PSXSFlyCamera : MonoBehaviour
    {
        public float speed = 4f;
        public float fastMultiplier = 3f;
        public float lookSensitivity = 2f;

        float _yaw;
        float _pitch;

        void OnEnable()
        {
            Vector3 e = transform.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        /// <summary>Places the camera at <paramref name="position"/> looking at <paramref name="target"/>.</summary>
        public void LookFrom(Vector3 position, Vector3 target)
        {
            transform.position = position;
            Vector3 dir = target - position;
            if (dir.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            OnEnable();
        }

        void Update()
        {
            if (PSXSInput.LookHeld)
            {
                Vector2 d = PSXSInput.MouseDelta * lookSensitivity;
                _yaw += d.x;
                _pitch = Mathf.Clamp(_pitch - d.y, -89f, 89f);
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }
            Vector3 move = Vector3.zero;
            if (PSXSInput.Held(PSXSInput.Key.W)) move += Vector3.forward;
            if (PSXSInput.Held(PSXSInput.Key.S)) move += Vector3.back;
            if (PSXSInput.Held(PSXSInput.Key.D)) move += Vector3.right;
            if (PSXSInput.Held(PSXSInput.Key.A)) move += Vector3.left;
            if (PSXSInput.Held(PSXSInput.Key.E)) move += Vector3.up;
            if (PSXSInput.Held(PSXSInput.Key.Q)) move += Vector3.down;
            if (move == Vector3.zero)
                return;
            float s = speed * (PSXSInput.Held(PSXSInput.Key.Shift) ? fastMultiplier : 1f);
            transform.Translate(move.normalized * s * Time.deltaTime, Space.Self);
        }
    }
}
