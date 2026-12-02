using System.Collections.Generic;
using UnityEngine;

namespace WH1PL4SH.Puzzles
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PressurePlateTrigger : MonoBehaviour
    {
        [SerializeField] private PressurePlateSettings settings;
        [SerializeField] private TriggerEffect[] effects = new TriggerEffect[0];
        [SerializeField] private LayerMask actorLayers = 1 << 6;
        [SerializeField] private Transform plateVisual;

        // Count colliders rather than a single enter/exit boolean. One actor may have several.
        private readonly HashSet<Collider> occupants = new HashSet<Collider>();
        private Vector3 visualRestPosition;
        private bool releasePending;
        private float releaseAt;

        public bool IsActive { get; private set; }
        public bool IsOccupied => occupants.Count > 0;
        public float RemainingReleaseDelay => releasePending
            ? Mathf.Max(0f, releaseAt - Time.fixedTime) : 0f;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            if (plateVisual != null)
                visualRestPosition = plateVisual.localPosition;

            if (settings == null)
            {
                Debug.LogError("Assign Pressure Plate Settings before using this plate.", this);
                enabled = false;
            }
        }

        private void OnTriggerEnter(Collider other) => TrackOccupant(other);

        // Also handles an actor already inside when the plate becomes enabled.
        private void OnTriggerStay(Collider other) => TrackOccupant(other);

        private void OnTriggerExit(Collider other)
        {
            occupants.Remove(other);
            BeginReleaseIfEmpty();
        }

        private bool IsValidOccupant(Collider other)
        {
            return other != null && other.enabled && !other.isTrigger
                && other.gameObject.activeInHierarchy && other.attachedRigidbody != null
                && (actorLayers.value & (1 << other.gameObject.layer)) != 0;
        }

        private void TrackOccupant(Collider other)
        {
            // Unity can deliver trigger messages to disabled behaviours.
            if (!isActiveAndEnabled || !IsValidOccupant(other))
                return;

            occupants.Add(other);
            releasePending = false;
            SetActive(true);
        }

        private void BeginReleaseIfEmpty()
        {
            if (IsOccupied || !IsActive || releasePending)
                return;

            releasePending = true;
            releaseAt = Time.fixedTime + settings.ReleaseDelay;
        }

        private void FixedUpdate()
        {
            // Disabled or destroyed occupants may not send an exit callback.
            occupants.RemoveWhere(other => !IsValidOccupant(other));
            BeginReleaseIfEmpty();

            if (releasePending && Time.fixedTime >= releaseAt)
            {
                releasePending = false;
                SetActive(false);
            }

            if (plateVisual != null)
            {
                Vector3 target = visualRestPosition;
                if (IsOccupied)
                    target += Vector3.down * settings.PressedDepth;

                plateVisual.localPosition = Vector3.MoveTowards(plateVisual.localPosition,
                    target, settings.VisualSpeed * Time.fixedDeltaTime);
            }
        }

        private void SetActive(bool active)
        {
            if (IsActive == active)
                return;

            IsActive = active;
            foreach (TriggerEffect effect in effects)
            {
                if (effect != null)
                    effect.SetTriggered(active);
            }
        }

        private void OnDisable()
        {
            occupants.Clear();
            releasePending = false;
            SetActive(false);
            if (plateVisual != null)
                plateVisual.localPosition = visualRestPosition;
        }
    }
}
