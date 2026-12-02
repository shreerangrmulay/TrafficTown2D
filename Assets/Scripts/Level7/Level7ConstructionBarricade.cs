using UnityEngine;

namespace TrafficTown2D.Level7
{
    public class Level7ConstructionBarricade : MonoBehaviour
    {
        private float lastHitTime = -10f;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandleHit(collision.gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleHit(other.gameObject);
        }

        private void HandleHit(GameObject go)
        {
            if (go.CompareTag("Player") || go.GetComponent<Level7PlayerCar>() != null)
            {
                if (Time.time - lastHitTime > 2.0f)
                {
                    lastHitTime = Time.time;
                    if (Level7FocusManager.Instance != null)
                    {
                        Level7FocusManager.Instance.RecordViolation("ROAD CLOSED! Follow the curved parkway detour.", 20, 15f);
                    }
                    Level7UIController ui = Object.FindAnyObjectByType<Level7UIController>();
                    if (ui != null)
                    {
                        ui.ShowFeedback("[!] ROAD CLOSED! Follow the curved parkway detour.", false);
                    }
                }
            }
        }
    }
}
