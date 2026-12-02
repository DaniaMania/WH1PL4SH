using UnityEngine;

namespace WH1PL4SH.Puzzles
{
    // Every effect receives the same signal, so a trigger does not need to know its type.
    public abstract class TriggerEffect : MonoBehaviour
    {
        public abstract void SetTriggered(bool active);
    }
}
