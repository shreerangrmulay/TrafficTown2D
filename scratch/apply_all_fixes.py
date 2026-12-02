import os

# 1. Update RoadBoundaryKeeper.cs
path_rbk = r'Assets/Scripts/Player/RoadBoundaryKeeper.cs'
with open(path_rbk, 'r', encoding='utf-8') as f:
    text_rbk = f.read()

crlf_rbk = '\r\n' in text_rbk
text_rbk = text_rbk.replace('\r\n', '\n')

old_enforce = """            if (isInsideRoad)
            {
                lastValidRoadPosition = clampedPos;
                hasValidPosition = true;
            }
            else
            {
                // Car attempted to leave road surface into grass!
                // Force back strictly to last valid road position or clamped position
                clampedPos = hasValidPosition ? lastValidRoadPosition : clampedPos;
                velocity = Vector2.zero;
            }"""

new_enforce = """            if (isInsideRoad)
            {
                lastValidRoadPosition = clampedPos;
                hasValidPosition = true;
            }
            else
            {
                // Car attempted to leave road surface into grass!
                // Nudge back strictly to last valid road position and deflect velocity
                clampedPos = hasValidPosition ? lastValidRoadPosition : clampedPos;
                if (hasValidPosition)
                {
                    Vector2 toRoad = (lastValidRoadPosition - currentPos).normalized;
                    float outwardSpeed = Vector2.Dot(velocity, -toRoad);
                    if (outwardSpeed > 0f)
                    {
                        velocity -= (-toRoad) * outwardSpeed;
                    }
                }
                else
                {
                    velocity = Vector2.zero;
                }
            }"""

assert old_enforce in text_rbk, "old_enforce not found in RoadBoundaryKeeper.cs"
text_rbk = text_rbk.replace(old_enforce, new_enforce, 1)

old_clamp9 = """        /// <summary>
        /// Level 9: Roundabout Rules.
        /// 3 interconnected roundabouts and corridors across town bounds.
        /// Allows free navigation through all approaches, curved corridors, roundabouts, and exits.
        /// </summary>
        private bool ClampLevel9(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)
        {
            float minX = -18.0f;
            float maxX = 54.0f;
            float minY = -22.0f;
            float maxY = 102.0f;

            bool valid = pos.x >= minX && pos.x <= maxX && pos.y >= minY && pos.y <= maxY;
            clamped.x = Mathf.Clamp(pos.x, minX, maxX);
            clamped.y = Mathf.Clamp(pos.y, minY, maxY);

            if (pos.x <= minX && vel.x < 0f) vel.x = 0f;
            if (pos.x >= maxX && vel.x > 0f) vel.x = 0f;
            if (pos.y <= minY && vel.y < 0f) vel.y = 0f;
            if (pos.y >= maxY && vel.y > 0f) vel.y = 0f;

            return valid;
        }"""

new_clamp9 = """        /// <summary>
        /// Level 9: Roundabout Rules.
        /// Seamless geometric containment across all 13 road segments, curves, and roundabouts.
        /// Strictly prevents the car from driving out into the grass, while ensuring smooth passage along every road.
        /// </summary>
        private bool ClampLevel9(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)
        {
            float x = pos.x;
            float y = pos.y;

            // 1. South Approach (Player spawn to R1 entry: Y: -22 to -7.5, X: -4.5 to 4.5)
            if (x >= -4.5f && x <= 4.5f && y >= -22.0f && y <= -7.5f)
            {
                clamped = pos;
                return true;
            }

            // 2. Roundabout 1: Center (0, 0), radius 2.5 to 9.6
            float d1 = Mathf.Sqrt(x * x + y * y);
            if (d1 >= 2.5f && d1 <= 9.6f)
            {
                clamped = pos;
                return true;
            }

            // 3. Connecting Road 1 Straight (X: 6 to 34, Y: -4.5 to 4.5)
            if (x >= 6.0f && x <= 34.0f && y >= -4.5f && y <= 4.5f)
            {
                clamped = pos;
                return true;
            }

            // 4. Connecting Road 1 Curve: Center (32, 10), radius 5.5 to 14.5, quadrant X >= 27, Y in [-4.5, 12.5]
            float d_c1 = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 10f) * (y - 10f));
            if (d_c1 >= 5.5f && d_c1 <= 14.5f && x >= 27.0f && y >= -4.5f && y <= 12.5f)
            {
                clamped = pos;
                return true;
            }

            // 5. R2 South Approach (X: 37.5 to 46.5, Y: 8.5 to 13.5)
            if (x >= 37.5f && x <= 46.5f && y >= 8.5f && y <= 13.5f)
            {
                clamped = pos;
                return true;
            }

            // 6. Roundabout 2: Center (42, 22), radius 2.8 to 10.6
            float d2 = Mathf.Sqrt((x - 42f) * (x - 42f) + (y - 22f) * (y - 22f));
            if (d2 >= 2.8f && d2 <= 10.6f)
            {
                clamped = pos;
                return true;
            }

            // 7. R2 North Exit (including Zebra Crossing: X: 37.5 to 46.5, Y: 30 to 46.5)
            if (x >= 37.5f && x <= 46.5f && y >= 30.0f && y <= 46.5f)
            {
                clamped = pos;
                return true;
            }

            // 8. Connecting Road 2 Curve 1: Center (34, 45), radius 4.0 to 12.2, quadrant X in [28, 46.5], Y in [40, 58]
            float d_c2_1 = Mathf.Sqrt((x - 34f) * (x - 34f) + (y - 45f) * (y - 45f));
            if (d_c2_1 >= 4.0f && d_c2_1 <= 12.2f && x >= 28.0f && x <= 46.5f && y >= 40.0f && y <= 58.0f)
            {
                clamped = pos;
                return true;
            }

            // 9. Connecting Road 2 Straight West (X: 6 to 36, Y: 48.5 to 57.5)
            if (x >= 6.0f && x <= 36.0f && y >= 48.5f && y <= 57.5f)
            {
                clamped = pos;
                return true;
            }

            // 10. Connecting Road 2 Curve 2: Center (8, 61), radius 4.0 to 12.2, quadrant X in [-4.5, 14], Y in [48, 66]
            float d_c2_2 = Mathf.Sqrt((x - 8f) * (x - 8f) + (y - 61f) * (y - 61f));
            if (d_c2_2 >= 4.0f && d_c2_2 <= 12.2f && x >= -4.5f && x <= 14.0f && y >= 48.0f && y <= 66.0f)
            {
                clamped = pos;
                return true;
            }

            // 11. R3 South Approach (X: -4.5 to 4.5, Y: 57 to 63.5)
            if (x >= -4.5f && x <= 4.5f && y >= 57.0f && y <= 63.5f)
            {
                clamped = pos;
                return true;
            }

            // 12. Roundabout 3: Center (0, 72), radius 3.0 to 12.2
            float d3 = Mathf.Sqrt(x * x + (y - 72f) * (y - 72f));
            if (d3 >= 3.0f && d3 <= 12.2f)
            {
                clamped = pos;
                return true;
            }

            // 13. R3 North Exit & Finish Corridor (X: -4.5 to 4.5, Y: 80 to 98.5)
            if (x >= -4.5f && x <= 4.5f && y >= 80.0f && y <= 98.5f)
            {
                clamped = pos;
                return true;
            }

            // Outside valid road surface (attempted to drive into grass)
            return false;
        }"""

assert old_clamp9 in text_rbk, "old_clamp9 not found in RoadBoundaryKeeper.cs"
text_rbk = text_rbk.replace(old_clamp9, new_clamp9, 1)

if crlf_rbk:
    text_rbk = text_rbk.replace('\n', '\r\n')

with open(path_rbk, 'w', encoding='utf-8') as f:
    f.write(text_rbk)
print("RoadBoundaryKeeper.cs successfully updated!")

# 2. Update Level9Bootstrap.cs
path_boot = r'Assets/Scripts/Level9/Level9Bootstrap.cs'
with open(path_boot, 'r', encoding='utf-8') as f:
    text_boot = f.read()

crlf_boot = '\r\n' in text_boot
text_boot = text_boot.replace('\r\n', '\n')

# A. Remove R3 decorative East and West stub exits
old_r3_stubs = """            // R3 Other arms (Decorative / Stub arms)
            // 1st Exit (East):
            BuildRoadCorridor(network.transform, "R3_Exit1_East", new Vector2(15f, 72f), new Vector2(8f, 7.2f), roadCol, shoulderCol, curbCol, lineCol, square, false);
            CreateSignPost(network.transform, "Sign_R3_Exit1", new Vector3(16f, 76.5f, 0f), "EXIT 1:\\nINDUSTRIAL", new Color(0.45f, 0.45f, 0.45f, 1f));

            // 2nd Exit (West):
            BuildRoadCorridor(network.transform, "R3_Exit2_West", new Vector2(-15f, 72f), new Vector2(8f, 7.2f), roadCol, shoulderCol, curbCol, lineCol, square, false);
            CreateSignPost(network.transform, "Sign_R3_Exit2", new Vector3(-16f, 76.5f, 0f), "EXIT 2:\\nRESIDENTIAL", new Color(0.25f, 0.5f, 0.75f, 1f));"""

new_r3_stubs = """            // R3 has only the South Approach and North Exit towards Town Center (unnecessary stub arms removed)"""

assert old_r3_stubs in text_boot, "old_r3_stubs not found in Level9Bootstrap.cs"
text_boot = text_boot.replace(old_r3_stubs, new_r3_stubs, 1)

# B. Finish line visual scaling and properly closed road terminus
old_finish = """            // Checkered Finish Line (Y = 96)
            GameObject finObj = CreateSprite(network.transform, "FinishLineVisual", new Vector3(0f, 96f, 0f), new Vector3(7.2f, 1.8f, 1f), Color.white, 5, finish);
            CreateCheckpointTrigger(network.transform, "Trigger_FinishLine", new Vector2(0f, 96f), new Vector2(7.2f, 2.5f), "FinishLine");"""

new_finish = """            // Checkered Finish Line (Y = 96) - scaled to fit 7.2m road exactly (native sprite is 5.12m x 1.28m)
            Vector3 finishScale = finish != null ? new Vector3(7.2f / 5.12f, 1.4f / 1.28f, 1f) : new Vector3(7.2f, 1.4f, 1f);
            GameObject finObj = CreateSprite(network.transform, "FinishLineVisual", new Vector3(0f, 96f, 0f), finishScale, Color.white, 5, finish);
            CreateCheckpointTrigger(network.transform, "Trigger_FinishLine", new Vector2(0f, 96f), new Vector2(7.2f, 3.5f), "FinishLine");

            // Road Closing Terminus at Y = 98 (properly caps the road end so it is not open into grass)
            CreateSprite(network.transform, "FinishEndCurb", new Vector3(0f, 98.15f, 0f), new Vector3(7.8f, 0.35f, 1f), curbCol, 1, square);
            CreateSprite(network.transform, "FinishEndShoulder", new Vector3(0f, 98.45f, 0f), new Vector3(8.4f, 0.6f, 1f), shoulderCol, -2, square);

            // Finish Gantry Structure
            CreateSprite(network.transform, "FinishPillarL", new Vector3(-3.85f, 96f, 0f), new Vector3(0.35f, 2.4f, 1f), new Color(0.2f, 0.2f, 0.25f, 1f), 15, square);
            CreateSprite(network.transform, "FinishPillarR", new Vector3(3.85f, 96f, 0f), new Vector3(0.35f, 2.4f, 1f), new Color(0.2f, 0.2f, 0.25f, 1f), 15, square);
            CreateSprite(network.transform, "FinishTopBeam", new Vector3(0f, 97.2f, 0f), new Vector3(8.0f, 0.5f, 1f), ThemeColors.SunYellow, 16, square);"""

assert old_finish in text_boot, "old_finish not found in Level9Bootstrap.cs"
text_boot = text_boot.replace(old_finish, new_finish, 1)

# C. RoundaboutCheckpointTrigger guarantee completion on finish line
old_cp_trigger = """        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.GetComponent<Level3PlayerCar>() != null)
            {
                if (CheckpointReached != null)
                {
                    CheckpointReached.Invoke(checkpointId);
                }
                else
                {
                    RoundaboutMissionController missionCtrl = UnityEngine.Object.FindAnyObjectByType<RoundaboutMissionController>();
                    if (missionCtrl != null)
                    {
                        missionCtrl.OnCheckpointReached(checkpointId);
                    }
                }
            }
        }"""

new_cp_trigger = """        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.GetComponent<Level3PlayerCar>() != null)
            {
                if (checkpointId == "FinishLine")
                {
                    if (Level9RoundaboutManager.Instance != null)
                    {
                        Level9RoundaboutManager.Instance.TriggerLevelCompletion();
                        return;
                    }
                }

                if (CheckpointReached != null)
                {
                    CheckpointReached.Invoke(checkpointId);
                }
                else
                {
                    RoundaboutMissionController missionCtrl = UnityEngine.Object.FindAnyObjectByType<RoundaboutMissionController>();
                    if (missionCtrl != null)
                    {
                        missionCtrl.OnCheckpointReached(checkpointId);
                    }
                }
            }
        }"""

assert old_cp_trigger in text_boot, "old_cp_trigger not found in Level9Bootstrap.cs"
text_boot = text_boot.replace(old_cp_trigger, new_cp_trigger, 1)

if crlf_boot:
    text_boot = text_boot.replace('\n', '\r\n')

with open(path_boot, 'w', encoding='utf-8') as f:
    f.write(text_boot)
print("Level9Bootstrap.cs successfully updated!")

# 3. Update RoundaboutMissionController.cs
path_mc = r'Assets/Scripts/Level9/RoundaboutMissionController.cs'
with open(path_mc, 'r', encoding='utf-8') as f:
    text_mc = f.read()

crlf_mc = '\r\n' in text_mc
text_mc = text_mc.replace('\r\n', '\n')

old_mc_cp = """        public void OnCheckpointReached(string checkpointId)
        {
            switch (checkpointId)
            {
                case "R1_ExitEast":
                    if (currentMissionIndex == 0)
                    {
                        StepProgressUpdated?.Invoke("Roundabout 1 Cleared! Proceed along Connecting Road 1.");
                        CompleteCurrentMission();
                    }
                    break;

                case "R2_Entered":
                    if (currentMissionIndex == 1)
                    {
                        StepProgressUpdated?.Invoke("Merged safely into Roundabout 2!");
                        CompleteCurrentMission();
                    }
                    break;

                case "R2_PedestrianCleared":
                    if (currentMissionIndex == 2)
                    {
                        StepProgressUpdated?.Invoke("Pedestrian yield completed! Head towards Roundabout 3.");
                        CompleteCurrentMission();
                    }
                    break;

                case "R3_Approach":
                    if (currentMissionIndex == 3)
                    {
                        StepProgressUpdated?.Invoke("Approaching Roundabout 3: Take 3rd Exit (North)!");
                        CompleteCurrentMission();
                    }
                    break;

                case "FinishLine":
                    if (currentMissionIndex == 4)
                    {
                        StepProgressUpdated?.Invoke("Congratulations! Town Center Reached!");
                        CompleteCurrentMission();
                    }
                    break;
            }
        }"""

new_mc_cp = """        public void OnCheckpointReached(string checkpointId)
        {
            switch (checkpointId)
            {
                case "R1_ExitEast":
                    if (currentMissionIndex <= 0)
                    {
                        StepProgressUpdated?.Invoke("Roundabout 1 Cleared! Proceed along Connecting Road 1.");
                        CompleteCurrentMission();
                    }
                    break;

                case "R2_Entered":
                    if (currentMissionIndex <= 1)
                    {
                        StepProgressUpdated?.Invoke("Merged safely into Roundabout 2!");
                        CompleteCurrentMission();
                    }
                    break;

                case "R2_PedestrianCleared":
                    if (currentMissionIndex <= 2)
                    {
                        StepProgressUpdated?.Invoke("Pedestrian yield completed! Head towards Roundabout 3.");
                        CompleteCurrentMission();
                    }
                    break;

                case "R3_Approach":
                    if (currentMissionIndex <= 3)
                    {
                        StepProgressUpdated?.Invoke("Approaching Roundabout 3: Take Exit North!");
                        CompleteCurrentMission();
                    }
                    break;

                case "FinishLine":
                    StepProgressUpdated?.Invoke("Congratulations! Town Center Reached!");
                    CompleteCurrentMission();
                    if (Level9RoundaboutManager.Instance != null)
                    {
                        Level9RoundaboutManager.Instance.TriggerLevelCompletion();
                    }
                    break;
            }
        }"""

assert old_mc_cp in text_mc, "old_mc_cp not found in RoundaboutMissionController.cs"
text_mc = text_mc.replace(old_mc_cp, new_mc_cp, 1)

if crlf_mc:
    text_mc = text_mc.replace('\n', '\r\n')

with open(path_mc, 'w', encoding='utf-8') as f:
    f.write(text_mc)
print("RoundaboutMissionController.cs successfully updated!")

# 4. Update Level9RoundaboutManager.cs
path_rm = r'Assets/Scripts/Level9/Level9RoundaboutManager.cs'
with open(path_rm, 'r', encoding='utf-8') as f:
    text_rm = f.read()

crlf_rm = '\r\n' in text_rm
text_rm = text_rm.replace('\r\n', '\n')

old_rm_start = """        private void Start()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }

            FindDependencies();
            SubscribeEvents();
            UpdateUI();
        }"""

new_rm_start = """        private void Start()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }

            FindDependencies();
            SubscribeEvents();

            // Explicitly sync current mission to UI immediately on Start
            if (missionController != null)
            {
                RoundaboutMissionData current = missionController.CurrentMission;
                if (current != null)
                {
                    OnMissionStarted(current);
                }
            }

            UpdateUI();
        }"""

assert old_rm_start in text_rm, "old_rm_start not found in Level9RoundaboutManager.cs"
text_rm = text_rm.replace(old_rm_start, new_rm_start, 1)

if crlf_rm:
    text_rm = text_rm.replace('\n', '\r\n')

with open(path_rm, 'w', encoding='utf-8') as f:
    f.write(text_rm)
print("Level9RoundaboutManager.cs successfully updated!")

# 5. Update Level9UIController.cs
path_ui = r'Assets/Scripts/Level9/Level9UIController.cs'
with open(path_ui, 'r', encoding='utf-8') as f:
    text_ui = f.read()

crlf_ui = '\r\n' in text_ui
text_ui = text_ui.replace('\r\n', '\n')

old_ui_goal = """        public void SetMissionGoalStatus(int status)
        {
            currentGoalStatus = status;
            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {currentMissionNumber} / {totalMissionsCount}",
                currentMissionTitle,
                new string[] { currentMissionObjective },
                new int[] { currentGoalStatus }
            );
        }"""

new_ui_goal = """        public void SetMissionGoalStatus(int status)
        {
            currentGoalStatus = status;

            // Fetch mission details if somehow empty so card never renders blank
            if (string.IsNullOrEmpty(currentMissionTitle))
            {
                var mc = UnityEngine.Object.FindAnyObjectByType<RoundaboutMissionController>();
                if (mc != null && mc.CurrentMission != null)
                {
                    currentMissionTitle = mc.CurrentMission.title;
                    currentMissionObjective = mc.CurrentMission.objective;
                    currentMissionNumber = mc.CurrentMissionNumber;
                    totalMissionsCount = mc.TotalMissions;
                }
            }

            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {currentMissionNumber} / {totalMissionsCount}",
                currentMissionTitle,
                string.IsNullOrEmpty(currentMissionObjective) ? new string[0] : new string[] { currentMissionObjective },
                new int[] { currentGoalStatus }
            );
        }"""

assert old_ui_goal in text_ui, "old_ui_goal not found in Level9UIController.cs"
text_ui = text_ui.replace(old_ui_goal, new_ui_goal, 1)

if crlf_ui:
    text_ui = text_ui.replace('\n', '\r\n')

with open(path_ui, 'w', encoding='utf-8') as f:
    f.write(text_ui)
print("Level9UIController.cs successfully updated!")
