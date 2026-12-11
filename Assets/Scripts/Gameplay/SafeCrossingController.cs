using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TrafficTown2D.Core;
using TrafficTown2D.Player;
using TrafficTown2D.Traffic;
using TrafficTown2D.UI;
using TrafficTown2D.Visuals;

namespace TrafficTown2D.Gameplay
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class SafeCrossingController : MonoBehaviour
    {
        [SerializeField] private CrossingZone crossingZone;
        [SerializeField] private TrafficLightController trafficLight;
        [SerializeField] private PedestrianSignalController pedestrianSignal;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private FeedbackController feedback;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private float stopZoneMinY = -3.8f;
        [SerializeField] private float stopZoneMaxY = -2.2f;
        [SerializeField] private float stopZoneCenterX = -1.5f;
        [SerializeField] private float stopZoneHalfWidth = 1.8f;
        [SerializeField] private float requiredStopSeconds = 1f;
        [SerializeField] private float crossingHalfWidth = 2.0f;
        [SerializeField] private float safeGapDistance = 4f;
        [SerializeField] private float laneVerticalRange = 2.25f;

        public event Action Completed;

        private Rigidbody2D body;
        private PlayerController playerController;
        private bool isLevel2;
        private bool inRoad;
        private bool enteredRoad;
        private bool countedCrossing;
        private bool countedSignalWait;
        private bool usedCrossing;
        private bool reachedSidewalk;
        private bool unsafeCrossing;
        private bool crossingWasSafe;
        private bool completed;
        private bool failed;
        private bool isSmoothCrossing;
        private Coroutine crossingCoroutine;
        private Coroutine headTurnRoutine;

        // Level 2 specific flags
        private bool stopPromptShown;
        private bool stoppedAtStopSign;
        private bool lookedLeft;
        private bool lookedRight;
        private bool checkedBothDirections;
        private bool crossedSafely;
        private float stopTimer;
        private float lastCollisionTime;

        public enum FailReason
        {
            CrossedOnRed,
            OutsideZebraCrossing,
            VehicleCollision,
            IncompleteObjectives
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            playerController = GetComponent<PlayerController>();
        }

        private void Start()
        {
            isLevel2 = SceneManager.GetActiveScene().name == SceneLoader.SecondLevelSceneName;
            if (isLevel2)
            {
                stopZoneMinY = -3.8f;
                stopZoneMaxY = -2.2f;
                stopZoneCenterX = -1.5f;
                stopZoneHalfWidth = 1.8f;
                transform.position = new Vector3(-2.2f, -3.1f, transform.position.z);
                Level2ModelDecorator decorator = GetComponent<Level2ModelDecorator>();
                if (decorator == null) decorator = gameObject.AddComponent<Level2ModelDecorator>();
                decorator.Build();
                levelUI?.UpdateLevel2Objectives(false, false, false);
                feedback?.Show("Stop at STOP sign, look both ways [Q & E], then wait for WALK.");
            }
            else
            {
                levelUI?.UpdateLevel1Objectives(false, false, false);
                feedback?.Show("Align with the zebra crossing, wait for WALK, then press [SPACE] to cross.");
            }
        }

        private void Update()
        {
            if (failed || completed) return;
            if (Time.timeScale <= 0.01f || LevelIntroController.HasActiveShowingIntro()) return;
            if (LevelIntroController.LastDismissFrame == Time.frameCount || Time.unscaledTime - LevelIntroController.LastDismissUnscaledTime < 0.18f) return;

            // Space key crossing trigger for both Level 1 and Level 2
            if (!isSmoothCrossing)
            {
                bool spacePressed = false;
                if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    spacePressed = true;
                }
                if (!spacePressed)
                {
                    try { if (Input.GetKeyDown(KeyCode.Space)) spacePressed = true; } catch { }
                }
                if (GameInputHelper.WasVirtualSpaceDown()) spacePressed = true;

                if (spacePressed)
                {
                    AttemptCrossing();
                    return;
                }
            }

            // In Level 2: handle stop challenge and looking controls
            if (isLevel2)
            {
                UpdateStopChallenge();
                UpdateLookControls();
            }

            // If player entered road manually, check signal state
            if (inRoad && !isSmoothCrossing)
            {
                bool signalSafe = (pedestrianSignal != null && pedestrianSignal.CurrentState == PedestrianSignalState.Walk) ||
                                  (trafficLight != null && trafficLight.CurrentState == TrafficLightState.Red);
                if (!signalSafe)
                {
                    FailWithReason(FailReason.CrossedOnRed);
                    return;
                }

                if (!IsUsingCrossing())
                {
                    FailWithReason(FailReason.OutsideZebraCrossing);
                    return;
                }
            }

            if (crossingZone != null && crossingZone.PlayerIsInside)
            {
                usedCrossing = true;
                if (enteredRoad && pedestrianSignal != null && pedestrianSignal.CurrentState == PedestrianSignalState.Walk && !unsafeCrossing)
                {
                    crossingWasSafe = true;
                }
            }
        }

        /// <summary>
        /// Called when player presses SPACE or triggers crossing.
        /// </summary>
        public void AttemptCrossing()
        {
            if (failed || completed || isSmoothCrossing) return;

            // Level 2 guard: Must look both ways (Q & E) before crossing!
            if (isLevel2 && (!lookedLeft || !lookedRight))
            {
                feedback?.Show("Remember to look both ways! Press [Q] and [E] first.");
                return;
            }

            bool isWalk = (pedestrianSignal != null && pedestrianSignal.CurrentState == PedestrianSignalState.Walk) ||
                          (trafficLight != null && trafficLight.CurrentState == TrafficLightState.Red);

            // 1. Signal check
            if (!isWalk)
            {
                FailWithReason(FailReason.CrossedOnRed);
                return;
            }

            // 2. Alignment check (for Level 1; in Level 2 we guide from stop sign to zebra crossing)
            if (!isLevel2 && !IsUsingCrossing())
            {
                FailWithReason(FailReason.OutsideZebraCrossing);
                return;
            }

            // 3. Initiate smooth crossing movement
            StartSmoothCrossing();
        }

        private void StartSmoothCrossing()
        {
            if (isSmoothCrossing || failed || completed) return;
            isSmoothCrossing = true;

            if (playerController != null)
            {
                playerController.IsMovementLocked = true;
            }
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }

            crossingCoroutine = StartCoroutine(SmoothCrossingRoutine());
        }

        private IEnumerator SmoothCrossingRoutine()
        {
            Vector3 startPos = transform.position;

            if (isLevel2)
            {
                // Ensure Objectives 1 & 2 are recognized
                stoppedAtStopSign = true;
                checkedBothDirections = true;
                levelUI?.UpdateLevel2Objectives(true, true, false);

                // Stage 1: Walk smoothly from STOP sign (-2.2f, -3.1f) towards zebra crosswalk entrance (0f, -1.4f)
                float elapsed1 = 0f;
                float dur1 = 1.0f;
                Vector3 pEntrance = new Vector3(0f, -1.4f, startPos.z);
                feedback?.Show("Crossing safely across the zebra crosswalk.");
                while (elapsed1 < dur1)
                {
                    elapsed1 += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed1 / dur1);
                    transform.position = Vector3.Lerp(startPos, pEntrance, t);
                    yield return null;
                }

                // Stage 2: Walk straight across the road to the opposite sidewalk (0f, 3.35f)
                float elapsed2 = 0f;
                float dur2 = 2.0f;
                Vector3 pExit = new Vector3(0f, 3.35f, startPos.z);
                while (elapsed2 < dur2)
                {
                    elapsed2 += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed2 / dur2);
                    transform.position = Vector3.Lerp(pEntrance, pExit, t);
                    yield return null;
                }

                // Objective 3: Safely reached the opposite sidewalk!
                usedCrossing = true;
                crossingWasSafe = true;
                crossedSafely = true;
                countedCrossing = true;
                levelUI?.UpdateLevel2Objectives(true, true, true);
                scoreManager?.RewardSafeAction(30);
                scoreManager?.RewardCompletion();
                feedback?.Show("Excellent! You stopped, checked both ways, and crossed safely!");

                yield return new WaitForSeconds(0.5f);
                CompleteLevel();
            }
            else
            {
                // Level 1 smooth crossing sequence
                float targetX = Mathf.Clamp(startPos.x, -1.2f, 1.2f);

                // Objective 1: "Use the crosswalk"
                usedCrossing = true;
                levelUI?.UpdateLevel1Objectives(true, false, false);
                feedback?.Show("Step 1: Using the zebra crossing.");

                float elapsed = 0f;
                float step1Duration = 0.9f;
                Vector3 pEntry = new Vector3(targetX, -1.4f, startPos.z);
                while (elapsed < step1Duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / step1Duration);
                    transform.position = Vector3.Lerp(startPos, pEntry, t);
                    yield return null;
                }

                // Objective 2: "Wait for WALK" (confirmed WALK signal)
                countedSignalWait = true;
                crossingWasSafe = true;
                scoreManager?.RewardWait();
                levelUI?.UpdateLevel1Objectives(true, true, false);
                feedback?.Show("Step 2: Walk signal active (Cars stopped before line).");

                yield return new WaitForSeconds(0.2f);

                // Traverse the road to the opposite sidewalk (Y ≈ 3.35f)
                elapsed = 0f;
                float step2Duration = 2.1f;
                Vector3 pExit = new Vector3(targetX, 3.35f, startPos.z);
                while (elapsed < step2Duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / step2Duration);
                    transform.position = Vector3.Lerp(pEntry, pExit, t);
                    yield return null;
                }

                // Objective 3: "Reach the sidewalk"
                reachedSidewalk = true;
                countedCrossing = true;
                scoreManager?.RewardCrossing();
                scoreManager?.RewardCompletion();
                levelUI?.UpdateLevel1Objectives(true, true, true);
                feedback?.Show("Step 3: Safely reached the opposite sidewalk!");

                yield return new WaitForSeconds(0.5f);
                CompleteLevel();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (failed || completed) return;

            if (other.GetComponent<RoadZone>() != null || other.gameObject.name == "RoadZone")
            {
                enteredRoad = true;
                inRoad = true;
                HandleRoadEntry();
            }

            if ((other.GetComponent<SafeZone>() != null || other.gameObject.name == "SafeZone") && enteredRoad && !completed)
            {
                bool isWalk = (pedestrianSignal != null && pedestrianSignal.CurrentState == PedestrianSignalState.Walk) ||
                              (trafficLight != null && trafficLight.CurrentState == TrafficLightState.Red);
                if (!isWalk)
                {
                    FailWithReason(FailReason.CrossedOnRed);
                    return;
                }

                if (!IsUsingCrossing())
                {
                    FailWithReason(FailReason.OutsideZebraCrossing);
                    return;
                }

                if (isLevel2)
                {
                    if (!stoppedAtStopSign || (!lookedLeft || !lookedRight))
                    {
                        FailWithReason(FailReason.IncompleteObjectives);
                        return;
                    }
                    crossedSafely = true;
                    levelUI?.UpdateLevel2Objectives(stoppedAtStopSign, checkedBothDirections, true);
                }
                else
                {
                    if (!usedCrossing || unsafeCrossing)
                    {
                        FailWithReason(FailReason.IncompleteObjectives);
                        return;
                    }
                }

                CompleteLevel();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<RoadZone>() != null || other.gameObject.name == "RoadZone")
            {
                inRoad = false;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (failed || completed) return;

            if (collision.collider.GetComponent<VehicleController>() == null &&
                !collision.gameObject.name.Contains("Car") &&
                !collision.gameObject.name.Contains("Vehicle"))
            {
                return;
            }

            FailWithReason(FailReason.VehicleCollision);

            Rigidbody2D vehicleBody = collision.rigidbody;
            if (vehicleBody != null)
            {
                vehicleBody.linearVelocity = Vector2.zero;
            }
        }

        private void HandleRoadEntry()
        {
            bool usingCrossing = IsUsingCrossing();
            if (usingCrossing)
            {
                usedCrossing = true;
                RewardCrossingUse();
                if (!isLevel2)
                {
                    levelUI?.UpdateLevel1Objectives(true, countedSignalWait, false);
                }
            }

            bool isWalk = (pedestrianSignal != null && pedestrianSignal.CurrentState == PedestrianSignalState.Walk) ||
                          (trafficLight != null && trafficLight.CurrentState == TrafficLightState.Red);

            if (!isWalk)
            {
                FailWithReason(FailReason.CrossedOnRed);
                return;
            }

            if (!usingCrossing)
            {
                FailWithReason(FailReason.OutsideZebraCrossing);
                return;
            }

            if (isLevel2)
            {
                if (!lookedLeft || !lookedRight)
                {
                    feedback?.Show("Remember to look both ways! Press [Q] and [E] first.");
                }

                if (!countedSignalWait)
                {
                    countedSignalWait = true;
                    scoreManager?.RewardSafeAction(10);
                    feedback?.Show("Good decision! You waited for the WALK signal.");
                }
                return;
            }

            if (!countedSignalWait)
            {
                countedSignalWait = true;
                scoreManager?.RewardWait();
                feedback?.Show("Good decision! You waited for the WALK signal.");
                levelUI?.UpdateLevel1Objectives(true, true, false);
            }
        }

        public void FailWithReason(FailReason reason)
        {
            if (failed || completed) return;

            failed = true;
            unsafeCrossing = true;
            if (crossingCoroutine != null) StopCoroutine(crossingCoroutine);

            if (playerController != null) playerController.IsMovementLocked = true;
            if (body != null) body.linearVelocity = Vector2.zero;

            scoreManager?.PenalizeUnsafe();

            string explanation = "";
            switch (reason)
            {
                case FailReason.CrossedOnRed:
                    explanation = "You crossed while the pedestrian signal was RED and traffic had a GREEN light!\n\n" +
                                  "Always wait for the pedestrian signal to display the green WALK icon before crossing. " +
                                  "Vehicles have the right of way during a green light.";
                    break;
                case FailReason.OutsideZebraCrossing:
                    explanation = "You stepped onto the road outside the zebra crossing!\n\n" +
                                  "You must cross using the zebra crossing! Look for the white stripes on the road. " +
                                  "Crossing outside marked paths is dangerous.";
                    break;
                case FailReason.VehicleCollision:
                    explanation = "You were hit by an oncoming vehicle!\n\n" +
                                  "Never step into the path of moving traffic. " +
                                  "Always wait for vehicles to come to a complete stop before crossing.";
                    break;
                case FailReason.IncompleteObjectives:
                    if (isLevel2)
                    {
                        explanation = "You did not complete all safety objectives before crossing!\n\n" +
                                      "You must stop at the STOP sign and look both ways ([Q] and [E]) before crossing safely.";
                    }
                    else
                    {
                        explanation = "You did not complete all safety objectives!\n\n" +
                                      "You must use the zebra crossing, wait for the green WALK signal, and reach the opposite sidewalk safely.";
                    }
                    break;
            }

            GameManager.Instance?.SetState(GameState.GameOver);
            Time.timeScale = 0f;
            levelUI?.ShowFailure(explanation);
        }

        private void CompleteLevel()
        {
            if (completed) return;

            if (isLevel2)
            {
                if (!stoppedAtStopSign || (!lookedLeft || !lookedRight) || !crossedSafely)
                {
                    FailWithReason(FailReason.IncompleteObjectives);
                    return;
                }

                completed = true;
                checkedBothDirections = true;
                scoreManager?.RewardSafeAction(30);
                scoreManager?.RewardCompletion();
                feedback?.Show("Great job! You looked both ways and crossed safely.");

                levelUI?.UpdateLevel2Objectives(true, true, true);
            }
            else
            {
                bool completedSafely = (usedCrossing || reachedSidewalk) && crossingWasSafe && !unsafeCrossing;
                if (!completedSafely)
                {
                    FailWithReason(FailReason.IncompleteObjectives);
                    return;
                }

                completed = true;
                if (!countedCrossing)
                {
                    countedCrossing = true;
                    scoreManager?.RewardCrossing();
                    feedback?.Show("Excellent! You used the zebra crossing.");
                }

                scoreManager?.RewardCompletion();
                levelUI?.UpdateLevel1Objectives(true, true, true);
            }

            GameManager.Instance?.SetState(GameState.LevelComplete);
            levelUI?.ShowCompletion();
            Completed?.Invoke();
        }

        private void UpdateStopChallenge()
        {
            if (stoppedAtStopSign) return;

            // Check if player is standing on the sidewalk curb waiting area
            if (!IsInsideStopZone())
            {
                stopTimer = 0f;
                return;
            }

            if (!stopPromptShown)
            {
                stopPromptShown = true;
                feedback?.Show("STOP AT THE STOP SIGN: Pause and look both ways [Q & E]");
            }

            bool standingStill = body == null || body.linearVelocity.sqrMagnitude < 0.05f;
            if (standingStill)
            {
                stopTimer += Time.deltaTime;
                if (stopTimer >= requiredStopSeconds)
                {
                    stoppedAtStopSign = true;
                    scoreManager?.RewardSafeAction(10);
                    feedback?.Show("Good stop at the STOP sign! Now look both ways [Q & E].");
                    levelUI?.UpdateLevel2Objectives(true, checkedBothDirections, false);
                }
            }
            else
            {
                stopTimer = 0f;
            }

            // Also auto-complete Objective 1 if player waits patiently for WALK signal
            if (!stoppedAtStopSign && pedestrianSignal != null && pedestrianSignal.CurrentState == PedestrianSignalState.Walk)
            {
                stoppedAtStopSign = true;
                scoreManager?.RewardSafeAction(10);
                levelUI?.UpdateLevel2Objectives(true, checkedBothDirections, false);
            }
        }

        private void UpdateLookControls()
        {
            Keyboard keyboard = Keyboard.current;

            // Q: Look Left (can be pressed anytime)
            bool qPressed = false;
            if (keyboard != null && keyboard.qKey.wasPressedThisFrame) qPressed = true;
            try { if (Input.GetKeyDown(KeyCode.Q)) qPressed = true; } catch { }
            if (GameInputHelper.WasVirtualQDown()) qPressed = true;

            if (qPressed)
            {
                lookedLeft = true;
                if (headTurnRoutine != null) StopCoroutine(headTurnRoutine);
                headTurnRoutine = StartCoroutine(HeadTurnRoutine(-15f));

                if (lookedRight)
                {
                    if (!checkedBothDirections)
                    {
                        checkedBothDirections = true;
                        scoreManager?.RewardSafeAction(10);
                        levelUI?.UpdateLevel2Objectives(stoppedAtStopSign, true, false);
                    }
                    feedback?.Show("Checked Left & Right! Ready to cross when signal is WALK.");
                }
                else
                {
                    feedback?.Show("Checked Left [Q]! Now check right [E].");
                }
            }

            // E: Look Right (can be pressed anytime)
            bool ePressed = false;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame) ePressed = true;
            try { if (Input.GetKeyDown(KeyCode.E)) ePressed = true; } catch { }
            if (GameInputHelper.WasVirtualEDown()) ePressed = true;

            if (ePressed)
            {
                lookedRight = true;
                if (headTurnRoutine != null) StopCoroutine(headTurnRoutine);
                headTurnRoutine = StartCoroutine(HeadTurnRoutine(15f));

                if (lookedLeft)
                {
                    if (!checkedBothDirections)
                    {
                        checkedBothDirections = true;
                        scoreManager?.RewardSafeAction(10);
                        levelUI?.UpdateLevel2Objectives(stoppedAtStopSign, true, false);
                    }
                    feedback?.Show("Checked Left & Right! Ready to cross when signal is WALK.");
                }
                else
                {
                    feedback?.Show("Checked Right [E]! Now check left [Q].");
                }
            }
        }

        private IEnumerator HeadTurnRoutine(float angle)
        {
            Transform visual = transform.Find("CharacterVisual");
            Transform head = transform.Find("CharacterVisual/Head");

            Quaternion targetRot = Quaternion.Euler(0f, 0f, angle);
            Vector3 headOffset = new Vector3(Mathf.Sign(angle) * 0.08f, 0.37f, 0f);
            Vector3 headOriginal = new Vector3(0f, 0.37f, 0f);

            float elapsed = 0f;
            while (elapsed < 0.12f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.12f;
                if (visual != null) visual.localRotation = Quaternion.Slerp(Quaternion.identity, targetRot, t);
                if (head != null) head.localPosition = Vector3.Lerp(headOriginal, headOffset, t);
                yield return null;
            }

            yield return new WaitForSeconds(0.2f);

            elapsed = 0f;
            while (elapsed < 0.12f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.12f;
                if (visual != null) visual.localRotation = Quaternion.Slerp(targetRot, Quaternion.identity, t);
                if (head != null) head.localPosition = Vector3.Lerp(headOffset, headOriginal, t);
                yield return null;
            }

            if (visual != null) visual.localRotation = Quaternion.identity;
            if (head != null) head.localPosition = headOriginal;
            headTurnRoutine = null;
        }

        private bool IsInsideStopZone()
        {
            Vector3 pos = transform.position;
            return Mathf.Abs(pos.x - stopZoneCenterX) <= stopZoneHalfWidth && pos.y >= stopZoneMinY && pos.y <= stopZoneMaxY;
        }

        private bool IsUsingCrossing()
        {
            return (crossingZone != null && crossingZone.PlayerIsInside) || Mathf.Abs(transform.position.x) <= crossingHalfWidth;
        }

        private void RewardCrossingUse()
        {
            if (countedCrossing) return;
            countedCrossing = true;

            if (isLevel2)
            {
                scoreManager?.RewardSafeAction(10);
                levelUI?.UpdateLevel2Objectives(stoppedAtStopSign, checkedBothDirections, false);
            }
        }
    }
}
