using System.Collections;
using UnityEngine;
using TrafficTown2D.Core;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Orchestrates all 6 sequential railway-crossing missions in Level 10:
    /// 1: Manned Gate & No-Overtaking, 2: Don't Block the Box, 3: Double-Track Second Train Trap,
    /// 4: Reckless Pedestrian & Cyclist Awareness, 5: Unmanned Rural Crossing (Stop + Q/E),
    /// 6: Emergency Engine Stall on Tracks ([R] Restart or [F] Evacuate).
    /// Supports full state reset on RETRY with zero leftover coroutines.
    /// </summary>
    public class Level10MissionManager : MonoBehaviour
    {
        public Vector3 PlayerSpawnPosition => new Vector3(Level10Layout.TownRoadX - Level10Layout.LaneHalfOffset, -12f, 0f);

        [SerializeField] private Level10PlayerCar player;
        [SerializeField] private RailwayCrossingController[] crossings;
        [SerializeField] private Level10Train[] trains;
        [SerializeField] private CrossingAIEntity[] mission1QueueCars;
        [SerializeField] private CrossingAIEntity[] mission2JamCars;
        [SerializeField] private CrossingAIEntity mission3ImpatientScooter;
        [SerializeField] private CrossingAIEntity mission4Pedestrian;
        [SerializeField] private CrossingAIEntity mission4Cyclist;
        [SerializeField] private CrossingAIEntity[] oncomingTraffic;
        [SerializeField] private GameObject lookLeftCone;
        [SerializeField] private GameObject lookRightCone;
        [SerializeField] private Transform finishWaypointArrow;

        private Level10MissionConfig[] missions;
        private int currentMissionIdx; // 0..5
        private int lastUiMissionIdx = -1;
        private int lastS0 = -1, lastS1 = -1, lastS2 = -1;

        // Mission-specific state flags
        private bool m1WarningStarted, m1TrainDispatched, m1TrainCleared, m1StoppedProperly;
        private bool m2JamStarted, m2ExitClear, m2EnteredBoxEarly;
        private float m2WaitTimer;
        private bool m3WarningStarted, m3Train1Cleared, m3Train2Dispatched, m3Train2Cleared, m3ScooterMoved;
        private bool m4WarningStarted, m4RecklessLaunched, m4TrainCleared;
        private bool m5StoppedAtLine, m5LookedLeft, m5LookedRight, m5TrainSpawned, m5TrainCleared;
        private bool m6StallTriggered, m6EngineRecovered, m6Completed;
        private float m6Countdown;
        private float m6IgnitionProgress;

        private Coroutine activeSequenceRoutine;
        private Coroutine coneHideRoutine;

        public void ConfigureSceneReferences(
            Level10PlayerCar playerCar,
            RailwayCrossingController[] crossingArray,
            Level10Train[] trainArray,
            CrossingAIEntity[] m1Queue,
            CrossingAIEntity[] m2Jam,
            CrossingAIEntity m3Scooter,
            CrossingAIEntity m4Ped,
            CrossingAIEntity m4Bike,
            CrossingAIEntity[] oncoming,
            GameObject leftCone,
            GameObject rightCone,
            Transform waypointMarker)
        {
            player = playerCar;
            crossings = crossingArray;
            trains = trainArray;
            mission1QueueCars = m1Queue;
            mission2JamCars = m2Jam;
            mission3ImpatientScooter = m3Scooter;
            mission4Pedestrian = m4Ped;
            mission4Cyclist = m4Bike;
            oncomingTraffic = oncoming;
            lookLeftCone = leftCone;
            lookRightCone = rightCone;
            finishWaypointArrow = waypointMarker;

            BindPlayerSignals();
        }

        private void Awake()
        {
            missions = Level10MissionDatabase.CreateDefaultMissions();
            ResolveSceneReferencesIfMissing();
        }

        private void Start()
        {
            ResolveSceneReferencesIfMissing();
            BindPlayerSignals();
            BeginFreshRun(showIntroModal: true);
        }

        private void ResolveSceneReferencesIfMissing()
        {
            if (player == null) player = FindAnyObjectByType<Level10PlayerCar>();
            if (crossings == null || crossings.Length < 6)
            {
                GameObject envGo = GameObject.Find("Environment");
                RailwayCrossingController[] found = envGo != null
                    ? envGo.GetComponentsInChildren<RailwayCrossingController>(false)
                    : FindObjectsByType<RailwayCrossingController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                System.Array.Sort(found, (a, b) => a.crossingIndex.CompareTo(b.crossingIndex));
                if (found.Length >= 6) crossings = found;
            }
            if (trains == null || trains.Length < 6)
            {
                GameObject env = GameObject.Find("Environment");
                Transform trainsTr = env != null ? env.transform.Find("Trains") : null;
                if (trainsTr != null)
                {
                    trains = new Level10Train[6];
                    for (int i = 0; i < 6; i++)
                    {
                        Transform t = trainsTr.Find($"Train_{i + 1}");
                        if (t != null) trains[i] = t.GetComponent<Level10Train>();
                    }
                }
            }
            if (player != null)
            {
                if (lookLeftCone == null) lookLeftCone = player.transform.Find("SightlineLeftCone")?.gameObject;
                if (lookRightCone == null) lookRightCone = player.transform.Find("SightlineRightCone")?.gameObject;
            }
            if (finishWaypointArrow == null)
            {
                finishWaypointArrow = GameObject.Find("ActiveStopWaypointMarker")?.transform;
            }
            Transform aiTr = GameObject.Find("Environment")?.transform.Find("AI_Entities");
            if (aiTr != null)
            {
                if (mission1QueueCars == null || mission1QueueCars.Length == 0)
                {
                    var f = aiTr.Find("M1_QueueCar_Front")?.GetComponent<CrossingAIEntity>();
                    var r = aiTr.Find("M1_QueueCar_Rear")?.GetComponent<CrossingAIEntity>();
                    if (f != null && r != null) mission1QueueCars = new[] { f, r };
                }
                if (mission2JamCars == null || mission2JamCars.Length == 0)
                {
                    var l = aiTr.Find("M2_JamCar_Lead")?.GetComponent<CrossingAIEntity>();
                    var m = aiTr.Find("M2_JamCar_Mid")?.GetComponent<CrossingAIEntity>();
                    var t = aiTr.Find("M2_JamCar_Tail")?.GetComponent<CrossingAIEntity>();
                    if (l != null && m != null && t != null) mission2JamCars = new[] { l, m, t };
                }
                if (mission3ImpatientScooter == null) mission3ImpatientScooter = aiTr.Find("M3_ImpatientScooter")?.GetComponent<CrossingAIEntity>();
                if (mission4Pedestrian == null) mission4Pedestrian = aiTr.Find("M4_RecklessPedestrian")?.GetComponent<CrossingAIEntity>();
                if (mission4Cyclist == null) mission4Cyclist = aiTr.Find("M4_RecklessCyclist")?.GetComponent<CrossingAIEntity>();
            }
        }

        private void OnDestroy()
        {
            UnbindPlayerSignals();
        }

        private void BindPlayerSignals()
        {
            if (player == null) player = FindAnyObjectByType<Level10PlayerCar>();
            if (player == null) return;

            player.LookLeftPressed -= OnPlayerLookLeft;
            player.LookLeftPressed += OnPlayerLookLeft;
            player.LookRightPressed -= OnPlayerLookRight;
            player.LookRightPressed += OnPlayerLookRight;
            player.RestartKeyTapped -= OnPlayerRestartTapped;
            player.RestartKeyTapped += OnPlayerRestartTapped;
            player.EvacuateKeyPressed -= OnPlayerEvacuatePressed;
            player.EvacuateKeyPressed += OnPlayerEvacuatePressed;
        }

        private void UnbindPlayerSignals()
        {
            if (player == null) return;
            player.LookLeftPressed -= OnPlayerLookLeft;
            player.LookRightPressed -= OnPlayerLookRight;
            player.RestartKeyTapped -= OnPlayerRestartTapped;
            player.EvacuateKeyPressed -= OnPlayerEvacuatePressed;
        }

        /// <summary>Resets all crossings, trains, AI, score (100), safety (100%), banners, and active coroutines.</summary>
        public void ResetLevel()
        {
            BeginFreshRun(showIntroModal: false);
        }

        private void BeginFreshRun(bool showIntroModal)
        {
            StopAllCoroutines();
            activeSequenceRoutine = null;
            coneHideRoutine = null;

            Level10Audio.Instance?.StopAllLoops();
            Level10SafetyManager.Instance?.ResetState();
            Level10UIController.Instance?.HideAllDynamicBanners();
            Level10UIController.Instance?.SetEmergencyStallHUD(false, 0f, 0f);

            if (lookLeftCone != null) lookLeftCone.SetActive(false);
            if (lookRightCone != null) lookRightCone.SetActive(false);

            ResetAllCrossingsAndTrains();
            ResetAllAI();

            if (player != null)
            {
                player.ResetToStart(PlayerSpawnPosition);
            }

            ClearAllMissionFlags();
            currentMissionIdx = 0;
            lastUiMissionIdx = -1;
            lastS0 = lastS1 = lastS2 = -1;

            if (showIntroModal)
            {
                Level10UIController.Instance?.ShowHowToPlayOnce();
            }
            else
            {
                Time.timeScale = 1f;
                GameManager.Instance?.SetState(GameState.Playing);
            }

            RefreshCurrentMissionUI(0, 0, 0);
            Level10UIController.Instance?.UpdateStatusPill("[ROAD CLEAR]", "Drive North toward Crossing 10-A", ThemeColors.GoGreen);
        }

        private void ResetAllCrossingsAndTrains()
        {
            if (crossings != null)
            {
                for (int i = 0; i < crossings.Length; i++)
                {
                    if (crossings[i] != null) crossings[i].ResetCrossingInstant(startOpen: true);
                }
            }

            if (trains != null)
            {
                for (int i = 0; i < trains.Length; i++)
                {
                    if (trains[i] != null) trains[i].ResetTrain();
                }
            }
        }

        private void ResetAllAI()
        {
            ResetArray(mission1QueueCars);
            ResetArray(mission2JamCars);
            if (mission3ImpatientScooter != null) mission3ImpatientScooter.ResetEntity();
            if (mission4Pedestrian != null) mission4Pedestrian.ResetEntity();
            if (mission4Cyclist != null) mission4Cyclist.ResetEntity();
            ResetArray(oncomingTraffic);
        }

        private static void ResetArray(CrossingAIEntity[] list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null) list[i].ResetEntity();
            }
        }

        private void ClearAllMissionFlags()
        {
            m1WarningStarted = m1TrainDispatched = m1TrainCleared = m1StoppedProperly = false;
            m2JamStarted = m2ExitClear = m2EnteredBoxEarly = false;
            m2WaitTimer = 0f;
            m3WarningStarted = m3Train1Cleared = m3Train2Dispatched = m3Train2Cleared = m3ScooterMoved = false;
            m4WarningStarted = m4RecklessLaunched = m4TrainCleared = false;
            m5StoppedAtLine = m5LookedLeft = m5LookedRight = m5TrainSpawned = m5TrainCleared = false;
            m6StallTriggered = m6EngineRecovered = m6Completed = false;
            m6Countdown = 6.0f;
            m6IgnitionProgress = 0f;
        }

        private void RefreshCurrentMissionUI(int s0, int s1, int s2)
        {
            if (missions == null || currentMissionIdx < 0 || currentMissionIdx >= missions.Length) return;
            if (lastUiMissionIdx == currentMissionIdx && lastS0 == s0 && lastS1 == s1 && lastS2 == s2) return;

            lastUiMissionIdx = currentMissionIdx;
            lastS0 = s0;
            lastS1 = s1;
            lastS2 = s2;

            Level10MissionConfig cfg = missions[currentMissionIdx];
            Level10UIController.Instance?.UpdateMissionHUD(cfg, new[] { s0, s1, s2 });

            if (finishWaypointArrow != null)
            {
                finishWaypointArrow.position = new Vector3(cfg.roadCenterX - Level10Layout.LaneHalfOffset, cfg.stopLineY, -0.05f);
            }
        }

        private void Update()
        {
            if (player == null || missions == null) return;
            if (Level10SafetyManager.Instance != null && Level10SafetyManager.Instance.HasFailedFatal) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            CheckDoubleYellowOvertaking();

            switch (currentMissionIdx)
            {
                case 0: UpdateMission1(); break;
                case 1: UpdateMission2(); break;
                case 2: UpdateMission3(); break;
                case 3: UpdateMission4(); break;
                case 4: UpdateMission5(); break;
                case 5: UpdateMission6(); break;
            }
        }

        private void CheckDoubleYellowOvertaking()
        {
            if (crossings == null) return;
            Vector2 p = player.transform.position;
            for (int i = 0; i < crossings.Length; i++)
            {
                RailwayCrossingController c = crossings[i];
                if (c != null && c.IsInsideDoubleYellowZone(p) && c.IsInWrongOvertakingLane(p))
                {
                    Level10SafetyManager.Instance?.TryApplyPenalty(
                        $"overtake_c{c.crossingIndex}",
                        3.0f,
                        25,
                        20f,
                        "[!] No overtaking near a railway crossing! (-25 pts)");
                    Level10UIController.Instance?.ShowSpeedoWarningBadge("NO OVERTAKING ZONE!");
                }
            }
        }

        private void CheckClosedGateViolation(RailwayCrossingController crossing, string failMessage)
        {
            if (crossing == null || crossing.IsSafeToCross) return;
            float py = player.transform.position.y;
            if (py > crossing.stopLineY + 1.0f && py < crossing.crossingCenterY + 4.5f)
            {
                player.StopCarImmediate();
                Level10SafetyManager.Instance?.TriggerFatalFailure(failMessage, 35, 30f);
            }
        }

        // ==================== MISSION 1: Manned Gate & No-Overtaking ====================
        private void UpdateMission1()
        {
            RailwayCrossingController c1 = crossings[0];
            Level10MissionConfig cfg = missions[0];
            float py = player.transform.position.y;

            if (!m1WarningStarted && py >= 6f)
            {
                m1WarningStarted = true;
                c1.SetWarningAndGates(true, true, true);
                Level10UIController.Instance?.UpdateStatusPill("[LIGHTS FLASHING]", "Stop behind white line & wait!", ThemeColors.StopRed);
            }

            if (m1WarningStarted && !m1TrainDispatched && py >= 12f)
            {
                m1TrainDispatched = true;
                trains[0].Dispatch(-52f, 56f, Level10Layout.Crossing1Y, 22f, Level10Layout.TownRoadX,
                    "Struck by express train at Crossing 10-A! Always wait behind the white line until gates lift and lights turn off.",
                    OnMission1TrainCleared);
            }

            if (m1WarningStarted && !m1TrainCleared)
            {
                if (py >= 11f && py <= c1.stopLineY + 0.5f && player.IsStopped && !c1.IsInWrongOvertakingLane(player.transform.position))
                {
                    m1StoppedProperly = true;
                }
                CheckClosedGateViolation(c1, "You bypassed a lowered railway gate while red lights were flashing!");
            }

            if (m1TrainCleared && c1.IsSafeToCross && py >= cfg.passCompleteY)
            {
                CompleteCurrentMission(cfg.rewardPoints, "Mission 1 Complete! Clean queue discipline (+30 pts)");
                return;
            }

            RefreshCurrentMissionUI(
                m1StoppedProperly ? 1 : 0,
                (m1TrainCleared && c1.IsSafeToCross) ? 1 : 0,
                0);
        }

        private void OnMission1TrainCleared()
        {
            if (currentMissionIdx != 0) return;
            m1TrainCleared = true;
            crossings[0].SetWarningAndGates(false, false, false);
            activeSequenceRoutine = StartCoroutine(ReleaseMission1QueueRoutine());
        }

        private IEnumerator ReleaseMission1QueueRoutine()
        {
            yield return new WaitUntil(() => crossings[0].IsSafeToCross);
            Level10UIController.Instance?.UpdateStatusPill("[GATES OPEN]", "Signals off — cross safely!", ThemeColors.GoGreen);
            if (mission1QueueCars != null)
            {
                for (int i = 0; i < mission1QueueCars.Length; i++)
                {
                    if (mission1QueueCars[i] != null)
                    {
                        mission1QueueCars[i].ReleaseDriveNorth(58f - i * 3.5f, 8.2f, deactivateOnArrival: true);
                    }
                    yield return new WaitForSeconds(0.25f);
                }
            }
        }

        // ==================== MISSION 2: Don't Block the Box ====================
        private void UpdateMission2()
        {
            RailwayCrossingController c2 = crossings[1];
            Level10MissionConfig cfg = missions[1];
            Vector2 p = player.transform.position;

            if (!m2JamStarted && p.y >= 68f)
            {
                m2JamStarted = true;
                Level10UIController.Instance?.UpdateStatusPill("[EXIT BLOCKED]", "Wait behind white line until box clears!", ThemeColors.Amber);
            }

            if (m2JamStarted && !m2ExitClear && c2.IsInsideKeepClearBox(p))
            {
                if (!m2EnteredBoxEarly)
                {
                    m2EnteredBoxEarly = true;
                    player.StopCarImmediate();
                    Level10SafetyManager.Instance?.TryApplyPenalty(
                        "block_box_m2",
                        5.0f,
                        35,
                        30f,
                        "[!] Never stop on railway tracks! Wait until the exit is clear! (-35 pts)");
                    RefreshCurrentMissionUI(2, 2, 0);
                    activeSequenceRoutine = StartCoroutine(TriggerBoxBlockFailureDelayed());
                }
                return;
            }

            bool stoppedSafelyBeforeLine = p.y >= 74f && p.y <= c2.stopLineY + 0.5f && player.IsStopped;
            if (m2JamStarted && !m2ExitClear && stoppedSafelyBeforeLine)
            {
                m2WaitTimer += Time.deltaTime;
                if (m2WaitTimer >= 2.3f)
                {
                    m2ExitClear = true;
                    ReleaseMission2TrafficJam();
                }
            }

            if (m2ExitClear && p.y >= cfg.passCompleteY)
            {
                CompleteCurrentMission(cfg.rewardPoints, "Mission 2 Complete! Never trapped on the tracks (+30 pts)");
                return;
            }

            RefreshCurrentMissionUI(
                stoppedSafelyBeforeLine || m2ExitClear ? 1 : 0,
                m2ExitClear ? 1 : 0,
                0);
        }

        private IEnumerator TriggerBoxBlockFailureDelayed()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            Level10SafetyManager.Instance?.TriggerFatalFailure(
                "You entered the yellow KEEP CLEAR railway box before traffic cleared ahead. Always wait behind the white stop line until a full car-length exit gap opens!",
                0, 0f);
        }

        private void ReleaseMission2TrafficJam()
        {
            Level10UIController.Instance?.UpdateStatusPill("[EXIT CLEAR]", "Full gap open beyond tracks — proceed!", ThemeColors.GoGreen);
            Level10SafetyManager.Instance?.RaiseInfoToast("Traffic ahead moved! Exit is clear — drive straight across without stopping.", true);
            if (mission2JamCars != null)
            {
                for (int i = 0; i < mission2JamCars.Length; i++)
                {
                    if (mission2JamCars[i] != null)
                    {
                        mission2JamCars[i].ReleaseDriveNorth(118f - i * 4f, 8.8f, deactivateOnArrival: true);
                    }
                }
            }
        }

        // ==================== MISSION 3: Double-Track / Second Train Trap ====================
        private void UpdateMission3()
        {
            RailwayCrossingController c3 = crossings[2];
            Level10MissionConfig cfg = missions[2];
            float py = player.transform.position.y;

            if (!m3WarningStarted && py >= 128f)
            {
                m3WarningStarted = true;
                c3.SetWarningAndGates(true, true, true);
                Level10UIController.Instance?.UpdateStatusPill("[DOUBLE TRACKS]", "WAIT! 2 tracks — wait for lights OFF & gates UP", ThemeColors.StopRed);
                trains[1].Dispatch(-54f, 58f, Level10Layout.Crossing3Y - Level10Layout.TrackSpacingDouble * 0.5f, 24f, Level10Layout.TownRoadX,
                    "Struck by Train #1 on near track! Stop behind the white line when warning lights flash.",
                    OnMission3Train1Cleared);
            }

            if (m3WarningStarted && !(m3Train2Cleared && c3.IsSafeToCross))
            {
                if (py > c3.stopLineY + 0.8f && py < c3.crossingCenterY + 5.5f)
                {
                    player.StopCarImmediate();
                    Level10SafetyManager.Instance?.TriggerFatalFailure(
                        "Never cross immediately after one train passes—always wait for the lights to stop and gates to lift in case a second train is approaching!",
                        40, 35f);
                    return;
                }
            }

            if (m3Train2Cleared && c3.IsSafeToCross && py >= cfg.passCompleteY)
            {
                CompleteCurrentMission(cfg.rewardPoints, "Mission 3 Complete! Survived the Second Train Trap (+35 pts)");
                return;
            }

            bool stoppedBeforeLine = py >= 136f && py <= c3.stopLineY + 0.5f;
            RefreshCurrentMissionUI(
                stoppedBeforeLine ? 1 : 0,
                (m3Train1Cleared && m3Train2Cleared) ? 1 : 0,
                c3.IsSafeToCross && m3Train2Cleared ? 1 : 0);
        }

        private void OnMission3Train1Cleared()
        {
            if (currentMissionIdx != 2) return;
            m3Train1Cleared = true;
            activeSequenceRoutine = StartCoroutine(DoubleTrackSecondTrainSequence());
        }

        private IEnumerator DoubleTrackSecondTrainSequence()
        {
            // Keep lights flashing & boom gates DOWN while impatient scooter edges forward!
            if (!m3ScooterMoved && mission3ImpatientScooter != null)
            {
                m3ScooterMoved = true;
                mission3ImpatientScooter.EdgeForward(Level10Layout.Crossing3Y - 6.7f, 2.4f);
            }
            Level10UIController.Instance?.ShowSpeedoWarningBadge("LIGHTS STILL FLASHING — STAY STOPPED!", 3.0f);
            Level10SafetyManager.Instance?.RaiseInfoToast("Train #1 cleared, but lights are STILL FLASHING! Wait for Train #2!", false);

            yield return new WaitForSeconds(3.0f);

            m3Train2Dispatched = true;
            trains[2].Dispatch(58f, -56f, Level10Layout.Crossing3Y + Level10Layout.TrackSpacingDouble * 0.5f, 29f, Level10Layout.TownRoadX,
                "Never cross immediately after one train passes—always wait for the lights to stop and gates to lift in case a second train is approaching!",
                OnMission3Train2Cleared);
        }

        private void OnMission3Train2Cleared()
        {
            if (currentMissionIdx != 2) return;
            m3Train2Cleared = true;
            crossings[2].SetWarningAndGates(false, false, false);
            Level10UIController.Instance?.UpdateStatusPill("[BOTH TRACKS CLEAR]", "Lights off & gates upright — cross safely!", ThemeColors.GoGreen);
        }

        // ==================== MISSION 4: Reckless Pedestrian & Cyclist ====================
        private void UpdateMission4()
        {
            RailwayCrossingController c4 = crossings[3];
            Level10MissionConfig cfg = missions[3];
            Vector2 p = player.transform.position;

            if (!m4WarningStarted && p.y >= 192f)
            {
                m4WarningStarted = true;
                c4.SetWarningAndGates(true, true, true);
                Level10UIController.Instance?.UpdateStatusPill("[KEEP CROSSWALK CLEAR]", "Stop behind white line & watch pedestrians!", ThemeColors.StopRed);
            }

            if (m4WarningStarted && !m4TrainCleared)
            {
                if (c4.IsInsideCrosswalkBuffer(p))
                {
                    Level10SafetyManager.Instance?.TryApplyPenalty(
                        "crosswalk_m4",
                        2.5f,
                        15,
                        12f,
                        "[!] Keep the crosswalk buffer in front of the gate clear! (-15 pts)");
                    Level10UIController.Instance?.ShowSpeedoWarningBadge("CLEAR CROSSWALK BUFFER!");
                }

                CheckClosedGateViolation(c4, "Never drive past closed gates or encroach onto active railway crossings!");

                if (!m4RecklessLaunched && p.y >= 196f && p.y <= c4.stopLineY + 0.4f && player.IsStopped)
                {
                    m4RecklessLaunched = true;
                    activeSequenceRoutine = StartCoroutine(Mission4RecklessSequence());
                }
            }

            if (m4TrainCleared && c4.IsSafeToCross && p.y >= cfg.passCompleteY)
            {
                CompleteCurrentMission(cfg.rewardPoints, "Mission 4 Complete! Safe defensive positioning (+25 pts)");
                return;
            }

            RefreshCurrentMissionUI(
                m4RecklessLaunched ? 1 : 0,
                m4TrainCleared ? 1 : 0,
                0);
        }

        private IEnumerator Mission4RecklessSequence()
        {
            if (mission4Pedestrian != null) mission4Pedestrian.TriggerRecklessCross();
            if (mission4Cyclist != null) mission4Cyclist.TriggerRecklessCross();

            Level10SafetyManager.Instance?.RaiseInfoToast("Notice how dangerous ducking under gates is—always wait safely behind the stop line!", false);

            yield return new WaitForSeconds(1.2f);

            trains[3].Dispatch(-54f, 56f, Level10Layout.Crossing4Y, 23f, Level10Layout.TownRoadX,
                "Struck by train at Town Crossing! Wait behind the stop line until the train clears and gates lift.",
                () =>
                {
                    if (currentMissionIdx != 3) return;
                    m4TrainCleared = true;
                    crossings[3].SetWarningAndGates(false, false, false);
                    Level10UIController.Instance?.UpdateStatusPill("[CROSSING OPEN]", "Lights off & gates up — proceed North!", ThemeColors.GoGreen);
                });
        }

        // ==================== MISSION 5: Unmanned Rural Crossing (Look & Listen) ====================
        private void UpdateMission5()
        {
            RailwayCrossingController c5 = crossings[4];
            Level10MissionConfig cfg = missions[4];
            float py = player.transform.position.y;

            if (py >= 295f && !m5TrainSpawned && (!m5StoppedAtLine || !m5LookedLeft || !m5LookedRight))
            {
                Level10UIController.Instance?.UpdateStatusPill("[UNMANNED CROSSING]", "STOP (0 KM/H), then press [Q] Left & [E] Right!", ThemeColors.Amber);
            }

            if (py >= 300f && py <= c5.stopLineY + 0.6f && player.IsStopped)
            {
                if (!m5StoppedAtLine)
                {
                    m5StoppedAtLine = true;
                    Level10SafetyManager.Instance?.RaiseInfoToast("Good full stop! Now press [Q] to Look Left and [E] to Look Right.", true);
                }
            }

            // Entering track before full Stop + Q + E scan
            if (py > c5.stopLineY + 1.0f && py < c5.crossingCenterY + 3.5f)
            {
                if (!m5StoppedAtLine || !m5LookedLeft || !m5LookedRight)
                {
                    player.StopCarImmediate();
                    Level10SafetyManager.Instance?.TriggerFatalFailure(
                        "At an Unmanned Railway Crossing with a STOP sign, you MUST stop to 0 KM/H behind the white line AND look both Left [Q] and Right [E] before crossing!",
                        35, 30f);
                    return;
                }

                if (trains[4].IsInDangerRangeOfRoad(24f))
                {
                    player.StopCarImmediate();
                    Level10SafetyManager.Instance?.TriggerFatalFailure(
                        "A freight train was approaching from the right! Never enter an unmanned crossing until approaching trains have passed completely.",
                        40, 35f);
                    return;
                }
            }

            if (m5TrainCleared && py >= cfg.passCompleteY)
            {
                CompleteCurrentMission(cfg.rewardPoints, "Mission 5 Complete! Mastered Stop-Look-Listen (+40 pts)");
                return;
            }

            RefreshCurrentMissionUI(
                m5StoppedAtLine ? 1 : 0,
                (m5LookedLeft && m5LookedRight) ? 1 : 0,
                m5TrainCleared ? 1 : 0);
        }

        private void OnPlayerLookLeft()
        {
            if (currentMissionIdx != 4) return;
            float py = player.transform.position.y;
            if (!m5StoppedAtLine && !(py >= 300f && py <= crossings[4].stopLineY + 0.6f && player.IsStopped))
            {
                Level10UIController.Instance?.ShowSightlineCallout("Come to 0 KM/H stop behind line first!", ThemeColors.Amber);
                return;
            }
            m5StoppedAtLine = true;
            m5LookedLeft = true;
            ShowConeBriefly(lookLeftCone);
            Level10UIController.Instance?.ShowSightlineCallout("Left Track Clear", ThemeColors.GoGreen);
        }

        private void OnPlayerLookRight()
        {
            if (currentMissionIdx != 4) return;
            float py = player.transform.position.y;
            if (!m5StoppedAtLine && !(py >= 300f && py <= crossings[4].stopLineY + 0.6f && player.IsStopped))
            {
                Level10UIController.Instance?.ShowSightlineCallout("Come to 0 KM/H stop behind line first!", ThemeColors.Amber);
                return;
            }
            m5StoppedAtLine = true;
            m5LookedRight = true;
            ShowConeBriefly(lookRightCone);
            Level10UIController.Instance?.ShowSightlineCallout("Train Approaching from Right!", ThemeColors.StopRed);

            if (!m5TrainSpawned)
            {
                m5TrainSpawned = true;
                trains[4].Dispatch(74f, -24f, Level10Layout.Crossing5Y, 19f, Level10Layout.RuralRoadX,
                    "Struck by local freight train at Unmanned Crossing! Wait for approaching trains from the right before crossing.",
                    () =>
                    {
                        if (currentMissionIdx != 4) return;
                        m5TrainCleared = true;
                        Level10UIController.Instance?.UpdateStatusPill("[TRACKS CLEAR]", "Freight train passed — cross safely!", ThemeColors.GoGreen);
                    });
            }
        }

        private void ShowConeBriefly(GameObject cone)
        {
            if (coneHideRoutine != null) StopCoroutine(coneHideRoutine);
            if (lookLeftCone != null) lookLeftCone.SetActive(cone == lookLeftCone);
            if (lookRightCone != null) lookRightCone.SetActive(cone == lookRightCone);
            coneHideRoutine = StartCoroutine(HideConesAfterDelay());
        }

        private IEnumerator HideConesAfterDelay()
        {
            yield return new WaitForSeconds(1.6f);
            if (lookLeftCone != null) lookLeftCone.SetActive(false);
            if (lookRightCone != null) lookRightCone.SetActive(false);
        }

        // ==================== MISSION 6: Emergency Engine Stall on Tracks ====================
        private void UpdateMission6()
        {
            if (m6Completed) return;
            RailwayCrossingController c6 = crossings[5];
            Level10MissionConfig cfg = missions[5];
            Vector2 p = player.transform.position;

            if (!m6StallTriggered && p.y >= Level10Layout.Crossing6Y - 2.2f)
            {
                m6StallTriggered = true;
                m6Countdown = 6.0f;
                m6IgnitionProgress = 0f;

                player.TriggerEngineStall();
                Level10Audio.Instance?.PlayEngineSputter();
                c6.SetWarningAndGates(true, true, true);

                Level10UIController.Instance?.UpdateStatusPill("[!] ENGINE STALLED ON TRACKS!", "TAP [R] TO RESTART OR [F] TO EXIT!", ThemeColors.StopRed);
                Level10UIController.Instance?.ShowSpeedoWarningBadge("ENGINE STALLED!", 5.5f);
                Level10UIController.Instance?.ShowFeedbackToast("[!] ENGINE STALLED ON TRACKS!", false);

                float stalledTrackY = Level10Layout.Crossing6Y - Level10Layout.TrackSpacingDouble * 0.5f;
                trains[5].Dispatch(-68f, 82f, stalledTrackY, 16.0f, Level10Layout.RuralRoadX,
                    "Train struck the stalled car! Either tap [R] rapidly (~2.5s) to restart & drive off OR press [F] immediately to exit and run behind the barrier!",
                    null);
            }

            if (m6StallTriggered && !m6Completed)
            {
                if (!m6EngineRecovered && !player.HasEvacuated)
                {
                    m6Countdown -= Time.deltaTime;
                    Level10UIController.Instance?.SetEmergencyStallHUD(true, m6Countdown, m6IgnitionProgress);

                    if (m6Countdown <= 0f)
                    {
                        player.StopCarImmediate();
                        Level10SafetyManager.Instance?.TriggerFatalFailure(
                            "Too slow! When stalled on tracks with bells ringing, tap [R] rapidly to restart OR press [F] to abandon the car and run behind the safety barrier!",
                            40, 35f);
                        return;
                    }
                }
                else
                {
                    Level10UIController.Instance?.SetEmergencyStallHUD(false, 0f, 1f);
                }

                if (m6EngineRecovered && (p.y >= cfg.passCompleteY || p.y <= Level10Layout.Crossing6Y - 8.0f))
                {
                    FinishMission6Success("Restarted engine and cleared the double tracks in time! (+50 pts)");
                }
            }

            RefreshCurrentMissionUI(m6StallTriggered ? 1 : 0, m6Completed ? 1 : 0, 0);
        }

        private void OnPlayerRestartTapped()
        {
            if (currentMissionIdx != 5 || !m6StallTriggered || m6EngineRecovered || player.HasEvacuated || m6Completed) return;

            m6IgnitionProgress = Mathf.Clamp01(m6IgnitionProgress + 0.145f);
            Level10Audio.Instance?.PlayStarterCrank(m6IgnitionProgress);
            Level10UIController.Instance?.SetEmergencyStallHUD(true, m6Countdown, m6IgnitionProgress);

            if (m6IgnitionProgress >= 0.99f)
            {
                m6EngineRecovered = true;
                player.RecoverFromStall();
                Level10UIController.Instance?.SetEmergencyStallHUD(false, 0f, 1f);
                Level10UIController.Instance?.HideSpeedoWarningBadge();
                Level10UIController.Instance?.UpdateStatusPill("[ENGINE RESTARTED!]", "ACCELERATE CLEAR OF TRACKS NOW!", ThemeColors.GoGreen);
                Level10UIController.Instance?.ShowFeedbackToast("ENGINE RESTARTED! Drive clear of the tracks immediately!", true);
            }
        }

        private void OnPlayerEvacuatePressed()
        {
            if (currentMissionIdx != 5 || !m6StallTriggered || m6Completed || player.HasEvacuated) return;

            m6EngineRecovered = false;
            Vector3 safeZone = new Vector3(Level10Layout.RuralRoadX - 5.2f, Level10Layout.Crossing6Y - 8.5f, 0f);
            player.ExecuteDriverEvacuation(safeZone);
            Level10UIController.Instance?.SetEmergencyStallHUD(false, 0f, 0f);
            Level10UIController.Instance?.HideSpeedoWarningBadge();
            Level10UIController.Instance?.UpdateStatusPill("[DRIVER SAFE!]", "Human life always comes first!", ThemeColors.GoGreen);
            Level10UIController.Instance?.ShowFeedbackToast("HEROIC CHOICE! You abandoned the vehicle and evacuated safely!", true);

            activeSequenceRoutine = StartCoroutine(CompleteEvacuationAfterMoment());
        }

        private IEnumerator CompleteEvacuationAfterMoment()
        {
            yield return new WaitForSeconds(2.2f);
            FinishMission6Success("Evacuated safely behind the barrier! Life always comes before property (+50 pts)");
        }

        private void FinishMission6Success(string toast)
        {
            if (m6Completed) return;
            m6Completed = true;
            Level10Audio.Instance?.StopAllLoops();
            Level10SafetyManager.Instance?.SetCompletedMissionsCount(6);
            Level10SafetyManager.Instance?.AddReward(missions[5].rewardPoints, toast);
            RefreshCurrentMissionUI(1, 1, 1);
            player.StopCarImmediate();
            player.SetControlEnabled(false);

            activeSequenceRoutine = StartCoroutine(ShowLevelCompleteAfterMoment());
        }

        private IEnumerator ShowLevelCompleteAfterMoment()
        {
            yield return new WaitForSecondsRealtime(1.0f);
            Level10UIController.Instance?.ShowLevelCompleteModal();
        }

        private void CompleteCurrentMission(int rewardPts, string toast)
        {
            int completedNow = currentMissionIdx + 1;
            Level10SafetyManager.Instance?.SetCompletedMissionsCount(completedNow);
            Level10SafetyManager.Instance?.AddReward(rewardPts, toast);

            if (currentMissionIdx < missions.Length - 1)
            {
                currentMissionIdx++;
                RefreshCurrentMissionUI(0, 0, 0);
                Level10UIController.Instance?.UpdateStatusPill("[NEXT CROSSING]", $"Proceed North to Mission {currentMissionIdx + 1}", ThemeColors.GoGreen);
            }
        }
    }
}
