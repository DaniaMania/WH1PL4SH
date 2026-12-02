using UnityEngine;

namespace WH1PL4SH.Puzzles
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CrusherEffect : TriggerEffect
    {
        public enum CycleState { Ready, Slamming, Holding, Retracting, Rearming }

        [SerializeField] private CrusherSettings settings;

        private Rigidbody body;
        private Vector3 raisedPosition;
        private Vector3 loweredPosition;
        private float waitRemaining;
        private bool signalActive;

        public CycleState State { get; private set; }
        public bool IsReady => State == CycleState.Ready;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            raisedPosition = body.position;

            if (settings == null)
            {
                Debug.LogError("Assign Crusher Settings before using this crusher.", this);
                enabled = false;
                return;
            }

            loweredPosition = raisedPosition - transform.up * settings.TravelDistance;
        }

        public override void SetTriggered(bool active)
        {
            bool justActivated = active && !signalActive;
            signalActive = active;

            // One press starts one complete cycle. New presses while busy are ignored.
            if (justActivated && IsReady)
                State = CycleState.Slamming;
        }

        private void FixedUpdate()
        {
            switch (State)
            {
                case CycleState.Slamming:
                    if (MoveTo(loweredPosition, settings.SlamSpeed))
                    {
                        waitRemaining = settings.BottomHoldTime;
                        State = CycleState.Holding;
                    }
                    break;

                case CycleState.Holding:
                    waitRemaining -= Time.fixedDeltaTime;
                    if (waitRemaining <= 0f)
                        State = CycleState.Retracting;
                    break;

                case CycleState.Retracting:
                    if (MoveTo(raisedPosition, settings.RetractSpeed))
                    {
                        waitRemaining = settings.RearmTime;
                        State = CycleState.Rearming;
                    }
                    break;

                case CycleState.Rearming:
                    waitRemaining -= Time.fixedDeltaTime;
                    if (waitRemaining <= 0f)
                        State = CycleState.Ready;
                    break;
            }
        }

        private bool MoveTo(Vector3 target, float speed)
        {
            Vector3 nextPosition = Vector3.MoveTowards(body.position, target,
                speed * Time.fixedDeltaTime);
            body.MovePosition(nextPosition);
            return (nextPosition - target).sqrMagnitude < 0.0001f;
        }

        private void OnDisable()
        {
            signalActive = false;
            waitRemaining = 0f;
            State = CycleState.Ready;
            if (body != null)
                body.position = raisedPosition;
        }
    }
}
