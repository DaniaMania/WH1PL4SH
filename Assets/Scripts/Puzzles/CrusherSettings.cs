using UnityEngine;

namespace WH1PL4SH.Puzzles
{
    [CreateAssetMenu(menuName = "Puzzles/Crusher Settings")]
    public sealed class CrusherSettings : ScriptableObject
    {
        [SerializeField, Min(0f)] private float travelDistance = 3f;
        [SerializeField, Min(0.01f)] private float slamSpeed = 12f;
        [SerializeField, Min(0.01f)] private float retractSpeed = 3f;
        [SerializeField, Min(0f)] private float bottomHoldTime = 0.35f;
        [SerializeField, Min(0f)] private float rearmTime = 0.6f;

        public float TravelDistance => travelDistance;
        public float SlamSpeed => slamSpeed;
        public float RetractSpeed => retractSpeed;
        public float BottomHoldTime => bottomHoldTime;
        public float RearmTime => rearmTime;
    }
}
