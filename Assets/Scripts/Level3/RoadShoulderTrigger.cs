using UnityEngine;

namespace TrafficTown2D.Level3
{
    /// <summary>
    /// Helper component on road shoulder trigger colliders to notify player car of off-road slowdown.
    /// </summary>
    public class RoadShoulderTrigger : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            Level3PlayerCar car = other.GetComponent<Level3PlayerCar>();
            if (car != null) car.SetOffRoad(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Level3PlayerCar car = other.GetComponent<Level3PlayerCar>();
            if (car != null) car.SetOffRoad(false);
        }
    }
}
