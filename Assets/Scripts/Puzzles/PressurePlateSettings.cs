using UnityEngine;

namespace WH1PL4SH.Puzzles
{
    [CreateAssetMenu(menuName = "Puzzles/Pressure Plate Settings")]
    public sealed class PressurePlateSettings : ScriptableObject
    {
        [SerializeField, Min(0f)] private float releaseDelay = 1f;
        [SerializeField, Min(0f)] private float pressedDepth = 0.08f;
        [SerializeField, Min(0.01f)] private float visualSpeed = 0.5f;

        public float ReleaseDelay => releaseDelay;
        public float PressedDepth => pressedDepth;
        public float VisualSpeed => visualSpeed;
    }
}
