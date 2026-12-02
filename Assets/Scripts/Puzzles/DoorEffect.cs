using UnityEngine;

namespace WH1PL4SH.Puzzles
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DoorEffect : TriggerEffect
    {
        [SerializeField] private DoorSettings settings;

        private Rigidbody body;
        private Vector3 closedPosition;
        private Vector3 openPosition;

        public bool WantsOpen { get; private set; }
        public bool IsOpen => body != null && (body.position - openPosition).sqrMagnitude < 0.0001f;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            closedPosition = body.position;

            if (settings == null)
            {
                Debug.LogError("Assign Door Settings before using this door.", this);
                enabled = false;
                return;
            }

            openPosition = closedPosition + transform.up * settings.TravelDistance;
        }

        public override void SetTriggered(bool active)
        {
            // Receiving the same value twice is harmless; motion has only one target.
            WantsOpen = active;
        }

        private void FixedUpdate()
        {
            Vector3 target = WantsOpen ? openPosition : closedPosition;
            body.MovePosition(Vector3.MoveTowards(body.position, target,
                settings.MoveSpeed * Time.fixedDeltaTime));
        }

        private void OnDisable()
        {
            WantsOpen = false;
            if (body != null)
                body.position = closedPosition;
        }
    }
}
