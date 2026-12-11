using System;
using UnityEngine;
using TMPro;

namespace TrafficTown2D.Level3
{
    public enum SignalState
    {
        Red,
        Yellow,
        Green
    }

    public class Level3TrafficLight : MonoBehaviour
    {
        [Header("Signal Renderers")]
        [SerializeField] private SpriteRenderer redLens;
        [SerializeField] private SpriteRenderer yellowLens;
        [SerializeField] private SpriteRenderer greenLens;
        [SerializeField] private TMP_Text signalLabel;

        [Header("State Colors")]
        [SerializeField] private Color redActive = new Color(1f, 0.15f, 0.15f, 1f);
        [SerializeField] private Color redDim = new Color(0.3f, 0.05f, 0.05f, 0.5f);
        [SerializeField] private Color yellowActive = new Color(1f, 0.85f, 0.15f, 1f);
        [SerializeField] private Color yellowDim = new Color(0.3f, 0.25f, 0.05f, 0.5f);
        [SerializeField] private Color greenActive = new Color(0.15f, 0.95f, 0.35f, 1f);
        [SerializeField] private Color greenDim = new Color(0.05f, 0.3f, 0.1f, 0.5f);

        [Header("Timing")]
        [SerializeField] private float redDuration = 4.5f;
        [SerializeField] private float yellowDuration = 2.0f;
        [SerializeField] private float greenDuration = 6.0f;
        [SerializeField] private float allRedClearance = 1.2f;

        private enum IntersectionPhase
        {
            PlayerGreen,
            PlayerYellow,
            AllRedToCross,
            CrossGreen,
            CrossYellow,
            AllRedToPlayer
        }

        private SignalState currentState = SignalState.Green;
        private SignalState crossTrafficState = SignalState.Red;
        private IntersectionPhase activePhase = IntersectionPhase.PlayerGreen;
        private float stateTimer;
        private bool isAutonomous = true;

        private SpriteRenderer crossRedLens;
        private SpriteRenderer crossYellowLens;
        private SpriteRenderer crossGreenLens;

        public SignalState CurrentState => currentState;
        public SignalState CrossTrafficState => isAutonomous
            ? crossTrafficState
            : (currentState == SignalState.Red ? SignalState.Green : SignalState.Red);
        public event Action<SignalState> StateChanged;

        private void Start()
        {
            EnsureCrossTrafficSignalPost();
            ApplyVisualState();
        }

        private void Update()
        {
            if (!isAutonomous)
            {
                ApplyVisualState();
                return;
            }

            stateTimer += Time.deltaTime;
            switch (activePhase)
            {
                case IntersectionPhase.PlayerGreen:
                    if (stateTimer >= greenDuration)
                        SetPhase(IntersectionPhase.PlayerYellow);
                    break;
                case IntersectionPhase.PlayerYellow:
                    if (stateTimer >= yellowDuration)
                        SetPhase(IntersectionPhase.AllRedToCross);
                    break;
                case IntersectionPhase.AllRedToCross:
                    if (stateTimer >= allRedClearance)
                        SetPhase(IntersectionPhase.CrossGreen);
                    break;
                case IntersectionPhase.CrossGreen:
                    if (stateTimer >= redDuration)
                        SetPhase(IntersectionPhase.CrossYellow);
                    break;
                case IntersectionPhase.CrossYellow:
                    if (stateTimer >= 1.5f)
                        SetPhase(IntersectionPhase.AllRedToPlayer);
                    break;
                case IntersectionPhase.AllRedToPlayer:
                    if (stateTimer >= allRedClearance)
                        SetPhase(IntersectionPhase.PlayerGreen);
                    break;
            }
        }

        private void SetPhase(IntersectionPhase nextPhase)
        {
            activePhase = nextPhase;
            stateTimer = 0f;
            SignalState prevPlayer = currentState;

            switch (nextPhase)
            {
                case IntersectionPhase.PlayerGreen:
                    currentState = SignalState.Green;
                    crossTrafficState = SignalState.Red;
                    break;
                case IntersectionPhase.PlayerYellow:
                    currentState = SignalState.Yellow;
                    crossTrafficState = SignalState.Red;
                    break;
                case IntersectionPhase.AllRedToCross:
                case IntersectionPhase.AllRedToPlayer:
                    currentState = SignalState.Red;
                    crossTrafficState = SignalState.Red;
                    break;
                case IntersectionPhase.CrossGreen:
                    currentState = SignalState.Red;
                    crossTrafficState = SignalState.Green;
                    break;
                case IntersectionPhase.CrossYellow:
                    currentState = SignalState.Red;
                    crossTrafficState = SignalState.Yellow;
                    break;
            }

            ApplyVisualState();
            if (currentState != prevPlayer)
            {
                StateChanged?.Invoke(currentState);
            }
        }

        public void SetState(SignalState newState)
        {
            currentState = newState;
            crossTrafficState = (newState == SignalState.Red) ? SignalState.Green : SignalState.Red;
            activePhase = newState switch
            {
                SignalState.Green => IntersectionPhase.PlayerGreen,
                SignalState.Yellow => IntersectionPhase.PlayerYellow,
                _ => IntersectionPhase.CrossGreen
            };
            stateTimer = 0f;
            ApplyVisualState();
            StateChanged?.Invoke(currentState);
        }

        public void SetAutonomous(bool autonomous)
        {
            isAutonomous = autonomous;
        }

        private void ApplyVisualState()
        {
            if (redLens != null) redLens.color = (currentState == SignalState.Red) ? redActive : redDim;
            if (yellowLens != null) yellowLens.color = (currentState == SignalState.Yellow) ? yellowActive : yellowDim;
            if (greenLens != null) greenLens.color = (currentState == SignalState.Green) ? greenActive : greenDim;

            SignalState ct = CrossTrafficState;
            if (crossRedLens != null) crossRedLens.color = (ct == SignalState.Red) ? redActive : redDim;
            if (crossYellowLens != null) crossYellowLens.color = (ct == SignalState.Yellow) ? yellowActive : yellowDim;
            if (crossGreenLens != null) crossGreenLens.color = (ct == SignalState.Green) ? greenActive : greenDim;

            if (signalLabel != null)
            {
                switch (currentState)
                {
                    case SignalState.Red:
                        signalLabel.text = "STOP";
                        signalLabel.color = redActive;
                        break;
                    case SignalState.Yellow:
                        signalLabel.text = "WAIT";
                        signalLabel.color = yellowActive;
                        break;
                    case SignalState.Green:
                        signalLabel.text = "GO";
                        signalLabel.color = greenActive;
                        break;
                }
            }
        }

        public void SetupLenses(SpriteRenderer red, SpriteRenderer yellow, SpriteRenderer green, TMP_Text label = null)
        {
            redLens = red;
            yellowLens = yellow;
            greenLens = green;
            signalLabel = label;
            ApplyVisualState();
        }

        private void EnsureCrossTrafficSignalPost()
        {
            if (crossRedLens != null) return;
            Transform parent = transform.parent;
            if (parent == null) return;

            GameObject existing = GameObject.Find("CrossTrafficSignalHead");
            if (existing != null) return;

            // Place a visible perpendicular cross-traffic signal head at the NE corner of the intersection
            GameObject crossPost = new GameObject("CrossTrafficSignalHead");
            crossPost.transform.SetParent(parent, false);
            crossPost.transform.position = new Vector3(4.1f, transform.position.y + 5.7f, 0f);
            crossPost.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            crossPost.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            Sprite bodySpr = GetComponent<SpriteRenderer>() != null ? GetComponent<SpriteRenderer>().sprite : null;
            Sprite lensSpr = redLens != null ? redLens.sprite : null;
            if (bodySpr != null)
            {
                var bsr = crossPost.AddComponent<SpriteRenderer>();
                bsr.sprite = bodySpr;
                bsr.sortingOrder = 5;
            }
            if (lensSpr != null)
            {
                crossRedLens = CreateCrossLens(crossPost.transform, "CrossRed", new Vector3(0f, 0.5f, -0.02f), lensSpr);
                crossYellowLens = CreateCrossLens(crossPost.transform, "CrossYellow", new Vector3(0f, 0.0f, -0.02f), lensSpr);
                crossGreenLens = CreateCrossLens(crossPost.transform, "CrossGreen", new Vector3(0f, -0.5f, -0.02f), lensSpr);
            }
        }

        private static SpriteRenderer CreateCrossLens(Transform parent, string name, Vector3 pos, Sprite spr)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(0.38f, 0.38f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = 6;
            return sr;
        }
    }
}
