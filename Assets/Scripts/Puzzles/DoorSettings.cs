using UnityEngine;

namespace WH1PL4SH.Puzzles
{
    [CreateAssetMenu(menuName = "Puzzles/Door Settings")]
    public sealed class DoorSettings : ScriptableObject
    {
        [SerializeField, Min(0f)] private float travelDistance = 3.5f;
        [SerializeField, Min(0.01f)] private float moveSpeed = 6f;

        public float TravelDistance => travelDistance;
        public float MoveSpeed => moveSpeed;
    }
}
