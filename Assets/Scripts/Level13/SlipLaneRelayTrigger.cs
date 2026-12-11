using UnityEngine;
using TrafficTown2D.Level11;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// Child BoxCollider2D trigger forwarding specific slip-lane sub-zone events to SlipLaneYieldZone.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class SlipLaneRelayTrigger : MonoBehaviour
    {
        [SerializeField] private SlipLaneYieldZone owner;
        [SerializeField] private SlipRelayKind kind;

        public void Configure(SlipLaneYieldZone zone, SlipRelayKind relayKind)
        {
            owner = zone;
            kind = relayKind;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (owner == null) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (kind == SlipRelayKind.SlipEntrySignal) owner.HandleSlipEntry(bike);
            else if (kind == SlipRelayKind.GiveWayMergeLine) owner.HandleGiveWayMergeEnter(bike);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (owner == null) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (kind == SlipRelayKind.PedestrianCrosswalkYield) owner.HandleSlipCrosswalkStay(bike);
            else if (kind == SlipRelayKind.GiveWayWaitZone) owner.HandleGiveWayWaitStay(bike);
        }
    }
}
