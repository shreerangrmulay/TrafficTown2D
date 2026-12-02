using UnityEngine;

namespace TrafficTown2D.Level10
{
    public enum CrossingEntityMode
    {
        QueuedCar,
        OncomingTraffic,
        ImpatientScooter,
        RecklessPedestrian,
        RecklessCyclist
    }

    /// <summary>
    /// Controls Level 10 AI vehicles (strictly lane-locked queued cars and oncoming traffic),
    /// Mission 3's impatient scooter, and Mission 4's reckless pedestrian/cyclist ducking under gates.
    /// </summary>
    public class CrossingAIEntity : MonoBehaviour
    {
        [SerializeField] private CrossingEntityMode mode = CrossingEntityMode.OncomingTraffic;
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float laneX;
        [SerializeField] private float startY;
        [SerializeField] private float endY;
        [SerializeField] private Vector3 initialPosition;
        [SerializeField] private Quaternion initialRotation = Quaternion.identity;

        [SerializeField] private bool isMoving;
        [SerializeField] private float targetY;
        [SerializeField] private bool despawnOnArrival;
        [SerializeField] private Vector3 crossStart;
        [SerializeField] private Vector3 crossEnd;
        [SerializeField] private float crossProgress;
        [SerializeField] private bool loopOncoming;

        public CrossingEntityMode Mode => mode;

        public void ConfigureOncoming(float x, float spawnY, float despawnY, float speed)
        {
            mode = CrossingEntityMode.OncomingTraffic;
            laneX = x;
            startY = spawnY;
            endY = despawnY;
            moveSpeed = speed;
            loopOncoming = true;
            initialPosition = new Vector3(laneX, startY, 0f);
            initialRotation = Quaternion.Euler(0f, 0f, 180f);
            ResetEntity();
            isMoving = true;
        }

        public void ConfigureQueuedCar(Vector3 spawnPos, float roadLaneX)
        {
            mode = CrossingEntityMode.QueuedCar;
            laneX = roadLaneX;
            initialPosition = spawnPos;
            initialRotation = Quaternion.identity;
            targetY = spawnPos.y;
            ResetEntity();
        }

        public void ConfigureImpatientScooter(Vector3 spawnPos)
        {
            mode = CrossingEntityMode.ImpatientScooter;
            laneX = spawnPos.x;
            initialPosition = spawnPos;
            initialRotation = Quaternion.identity;
            targetY = spawnPos.y;
            ResetEntity();
        }

        public void ConfigureRecklessCrosser(CrossingEntityMode crosserMode, Vector3 from, Vector3 to, float speed)
        {
            mode = crosserMode;
            crossStart = from;
            crossEnd = to;
            moveSpeed = speed;
            initialPosition = from;
            float angle = to.x >= from.x ? -90f : 90f;
            initialRotation = Quaternion.Euler(0f, 0f, angle);
            ResetEntity();
        }

        public void ReleaseDriveNorth(float destinationY, float speed, bool deactivateOnArrival = true)
        {
            targetY = destinationY;
            moveSpeed = speed;
            despawnOnArrival = deactivateOnArrival;
            isMoving = true;
            gameObject.SetActive(true);
        }

        public void EdgeForward(float toY, float speed)
        {
            targetY = toY;
            moveSpeed = speed;
            despawnOnArrival = false;
            isMoving = true;
            gameObject.SetActive(true);
        }

        public void TriggerRecklessCross()
        {
            crossProgress = 0f;
            isMoving = true;
            gameObject.SetActive(true);
        }

        public void ResetEntity()
        {
            transform.position = initialPosition;
            transform.rotation = initialRotation;
            crossProgress = 0f;
            despawnOnArrival = false;
            isMoving = mode == CrossingEntityMode.OncomingTraffic;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (Time.timeScale <= 0.01f || !isMoving) return;

            if (mode == CrossingEntityMode.OncomingTraffic)
            {
                Vector3 pos = transform.position;
                pos.y -= moveSpeed * Time.deltaTime;
                pos.x = Level10Layout.GetRoadCenterXAtY(pos.y) - Level10Layout.LaneHalfOffset;
                float roadAngle = Level10Layout.GetRoadHeadingAngleAtY(pos.y);
                transform.rotation = Quaternion.Euler(0f, 0f, 180f + roadAngle);

                if (pos.y <= endY && loopOncoming)
                {
                    pos.y = startY;
                    pos.x = Level10Layout.GetRoadCenterXAtY(pos.y) - Level10Layout.LaneHalfOffset;
                }
                transform.position = pos;
                return;
            }

            if (mode == CrossingEntityMode.QueuedCar || mode == CrossingEntityMode.ImpatientScooter)
            {
                Vector3 pos = transform.position;
                pos.y = Mathf.MoveTowards(pos.y, targetY, moveSpeed * Time.deltaTime);
                pos.x = laneX;
                transform.position = pos;

                if (Mathf.Approximately(pos.y, targetY))
                {
                    isMoving = false;
                    if (despawnOnArrival)
                    {
                        gameObject.SetActive(false);
                    }
                }
                return;
            }

            if (mode == CrossingEntityMode.RecklessPedestrian || mode == CrossingEntityMode.RecklessCyclist)
            {
                float dist = Mathf.Max(0.1f, Vector3.Distance(crossStart, crossEnd));
                crossProgress += (moveSpeed / dist) * Time.deltaTime;
                Vector3 basePos = Vector3.Lerp(crossStart, crossEnd, Mathf.Clamp01(crossProgress));
                float bob = Mathf.Sin(crossProgress * 28f) * (mode == CrossingEntityMode.RecklessPedestrian ? 0.10f : 0.05f);
                basePos.y += bob;
                transform.position = basePos;

                if (crossProgress >= 1f)
                {
                    isMoving = false;
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.GetComponent<Level10PlayerCar>() != null)
            {
                Level10SafetyManager.Instance?.TryApplyPenalty(
                    "ai_collision",
                    1.6f,
                    20,
                    15f,
                    "[!] Vehicle collision! Keep a safe following distance & stay in your lane. (-20 pts)");
            }
        }
    }
}
