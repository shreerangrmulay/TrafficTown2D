using UnityEngine;
using TrafficTown2D.Level11;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// Child trigger behind the primary car stop line that prompts the rider
    /// (without penalty) to advance into the green Two-Wheeler Stop-Box.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BehindQueueGuidanceRelay : MonoBehaviour
    {
        [SerializeField] private AdvanceStopBoxZone owner;

        public void SetOwner(AdvanceStopBoxZone stopBoxZone) => owner = stopBoxZone;

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandleBehindQueueStay(bike);
        }
    }
}
