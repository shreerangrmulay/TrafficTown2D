using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Animates a multi-car 2D train (express passenger or freight) across a railway track,
    /// driving Doppler horn cues, rhythmic rail clatter, camera micro-shake, and fatal collision checks.
    /// </summary>
    public class Level10Train : MonoBehaviour
    {
        public static readonly List<Level10Train> ActiveTrains = new List<Level10Train>();

        [SerializeField] private float speed = 22f;
        [SerializeField] private float roadCenterX = 0f;
        [SerializeField] private float clearRoadOffset = 22f;

        private float startX;
        private float endX;
        private float trackY;
        private int moveDirection = 1;
        private bool isMoving;
        private bool clearedFired;
        private bool hornApproachPlayed;
        private bool hornPassPlayed;
        private string collisionExplanation = "Train collision! Always obey railway crossing signals and wait until tracks are clear.";
        private Action onClearedCallback;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform headlightCone;

        public bool IsMoving => isMoving;
        public float Speed => speed;
        public float TrackY => trackY;
        public int MoveDirection => moveDirection;

        private void Awake()
        {
            if (GetComponent<BoxCollider2D>() == null)
            {
                BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(28f, 2.25f);
            }
            if (visualRoot == null) visualRoot = transform.Find("VisualRoot");
            if (headlightCone == null && visualRoot != null) headlightCone = visualRoot.Find("HeadlightCone");
        }

        private void OnEnable()
        {
            if (!ActiveTrains.Contains(this)) ActiveTrains.Add(this);
        }

        private void OnDisable()
        {
            ActiveTrains.Remove(this);
        }

        public void ConfigureVisualRoot(Transform root, Transform beam)
        {
            visualRoot = root;
            headlightCone = beam;
        }

        /// <summary>Launches the train across the track from startX to endX.</summary>
        public void Dispatch(
            float fromX,
            float toX,
            float y,
            float trainSpeed,
            float roadX,
            string failExplanation,
            Action onCleared = null)
        {
            startX = fromX;
            endX = toX;
            trackY = y;
            speed = Mathf.Max(8f, trainSpeed);
            roadCenterX = roadX;
            collisionExplanation = failExplanation;
            onClearedCallback = onCleared;

            moveDirection = toX >= fromX ? 1 : -1;
            transform.position = new Vector3(startX, trackY, 0f);
            if (visualRoot != null)
            {
                visualRoot.localScale = new Vector3(moveDirection, 1f, 1f);
            }
            if (headlightCone != null)
            {
                headlightCone.gameObject.SetActive(true);
            }

            clearedFired = false;
            hornApproachPlayed = false;
            hornPassPlayed = false;
            isMoving = true;
            gameObject.SetActive(true);

            Level10Audio.Instance?.PlayTrainHorn(0.32f, true);
        }

        /// <summary>Stops and parks the train cleanly off-screen for Reset/Retry.</summary>
        public void ResetTrain()
        {
            isMoving = false;
            clearedFired = false;
            hornApproachPlayed = false;
            hornPassPlayed = false;
            onClearedCallback = null;
            transform.position = new Vector3(-120f, trackY, 0f);
            gameObject.SetActive(false);
        }

        /// <summary>Returns normalized proximity [0..1] near the road crossing.</summary>
        public float GetCrossingProximity(Vector2 playerPos)
        {
            if (!isMoving) return 0f;
            float distToPlayer = Vector2.Distance(transform.position, playerPos);
            return Mathf.Clamp01(1f - (distToPlayer / 38f));
        }

        /// <summary>True while the train body overlaps or is within danger range of the road.</summary>
        public bool IsInDangerRangeOfRoad(float range = 24f)
        {
            if (!isMoving) return false;
            float dist = Mathf.Abs(transform.position.x - roadCenterX);
            return dist <= range;
        }

        private void Update()
        {
            if (!isMoving || Time.timeScale <= 0.01f) return;

            Vector3 pos = transform.position;
            pos.x += moveDirection * speed * Time.deltaTime;
            transform.position = pos;

            float distToRoad = Mathf.Abs(pos.x - roadCenterX);
            bool approachingRoad = moveDirection > 0 ? (pos.x < roadCenterX) : (pos.x > roadCenterX);
            float prox = Mathf.Clamp01(1f - (distToRoad / 42f));

            if (!hornApproachPlayed && approachingRoad && distToRoad < 32f)
            {
                hornApproachPlayed = true;
                Level10Audio.Instance?.PlayTrainHorn(Mathf.Max(0.45f, prox), true);
            }

            if (!hornPassPlayed && distToRoad < 6f)
            {
                hornPassPlayed = true;
                Level10Audio.Instance?.PlayTrainHorn(0.95f, false);
            }

            if (!clearedFired)
            {
                bool pastRoad = moveDirection > 0
                    ? (pos.x > roadCenterX + clearRoadOffset)
                    : (pos.x < roadCenterX - clearRoadOffset);
                if (pastRoad)
                {
                    clearedFired = true;
                    onClearedCallback?.Invoke();
                }
            }

            bool finished = moveDirection > 0 ? (pos.x >= endX) : (pos.x <= endX);
            if (finished)
            {
                isMoving = false;
                gameObject.SetActive(false);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHandlePlayerHit(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryHandlePlayerHit(other);
        }

        private void TryHandlePlayerHit(Collider2D other)
        {
            if (!isMoving) return;
            Level10PlayerCar player = other.GetComponent<Level10PlayerCar>();
            if (player == null) return;
            if (player.HasEvacuated) return; // Driver already abandoned stalled car safely

            player.StopCarImmediate();
            Level10SafetyManager.Instance?.TriggerFatalFailure(collisionExplanation, 40, 35f);
        }
    }
}
