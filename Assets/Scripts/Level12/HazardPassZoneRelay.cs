using UnityEngine;
using TrafficTown2D.Level11;

namespace TrafficTown2D.Level12
{
    /// <summary>Helper child trigger around HazardObstacleVehicle covering the Lane 2/3 overtake zone.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class HazardPassZoneRelay : MonoBehaviour
    {
        [SerializeField] private HazardObstacleVehicle owner;

        public void SetOwner(HazardObstacleVehicle hazardOwner) => owner = hazardOwner;

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandlePassZoneEnter(bike);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandlePassZoneStay(bike);
        }
    }
}
