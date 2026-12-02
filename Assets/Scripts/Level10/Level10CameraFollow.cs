using UnityEngine;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Smooth top-down camera follow for Level 10.
    /// Supports Look Left/Right panning [Q/E], evacuated driver tracking in Mission 6,
    /// and proximity-based micro-shake + rail clatter SFX when trains pass.
    /// </summary>
    public class Level10CameraFollow : MonoBehaviour
    {
        [SerializeField] private Level10PlayerCar playerCar;
        [SerializeField] private float followSmooth = 7.5f;
        [SerializeField] private float lookAheadY = 3.2f;
        [SerializeField] private float panSmooth = 6.5f;

        private float currentPanX;
        private float seedOffset;

        private void Awake()
        {
            seedOffset = Random.Range(0f, 100f);
        }

        public void SetPlayer(Level10PlayerCar car)
        {
            playerCar = car;
        }

        private void LateUpdate()
        {
            if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<Level10PlayerCar>();
                if (playerCar == null) return;
            }

            Transform focusTarget = (playerCar.HasEvacuated && playerCar.EvacuatedDriverTransform != null)
                ? playerCar.EvacuatedDriverTransform
                : playerCar.transform;

            currentPanX = Mathf.Lerp(currentPanX, playerCar.LookPanOffsetX, panSmooth * Time.deltaTime);

            float maxTrainProx = 0f;
            float maxTrainSpeedNorm = 0f;
            Vector2 pPos = playerCar.transform.position;
            var trains = Level10Train.ActiveTrains;
            for (int i = 0; i < trains.Count; i++)
            {
                Level10Train tr = trains[i];
                if (tr != null && tr.IsMoving)
                {
                    float prox = tr.GetCrossingProximity(pPos);
                    if (prox > maxTrainProx)
                    {
                        maxTrainProx = prox;
                        maxTrainSpeedNorm = Mathf.Clamp01(tr.Speed / 30f);
                    }
                }
            }

            Level10Audio.Instance?.SetRailClatter(maxTrainProx, maxTrainSpeedNorm);

            Vector3 shake = Vector3.zero;
            if (maxTrainProx > 0.2f && Time.timeScale > 0.01f)
            {
                float mag = (maxTrainProx - 0.2f) * 0.22f;
                float t = Time.unscaledTime * 38f + seedOffset;
                shake = new Vector3((Mathf.PerlinNoise(t, 0f) - 0.5f) * 2f * mag,
                                    (Mathf.PerlinNoise(0f, t) - 0.5f) * 2f * mag, 0f);
            }

            Vector3 desired = new Vector3(
                focusTarget.position.x + currentPanX,
                focusTarget.position.y + (playerCar.HasEvacuated ? 0.5f : lookAheadY),
                -10f);

            Vector3 smoothed = Vector3.Lerp(transform.position, desired, followSmooth * Time.deltaTime);
            transform.position = smoothed + shake;
        }
    }
}
