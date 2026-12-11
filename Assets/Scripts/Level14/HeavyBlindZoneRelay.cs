using UnityEngine;
using TrafficTown2D.Level11;

namespace TrafficTown2D.Level14
{
    /// <summary>Child trigger attached to each blind-spot overlay or LeftUndertakeZone on heavy vehicles.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class HeavyBlindZoneRelay : MonoBehaviour
    {
        [SerializeField] private HeavyVehicleBlindSpot owner;
        [SerializeField] private BlindZoneKind zoneKind;

        public void Configure(HeavyVehicleBlindSpot blindSpotOwner, BlindZoneKind kind)
        {
            owner = blindSpotOwner;
            zoneKind = kind;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandleZoneEnter(zoneKind, bike);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandleZoneExit(zoneKind, bike);
        }
    }
}
