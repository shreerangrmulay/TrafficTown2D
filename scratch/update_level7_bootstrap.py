import os

bootstrap_path = r'Assets/Scripts/Level7/Level7Bootstrap.cs'
with open(bootstrap_path, 'r', encoding='utf-8') as f:
    text = f.read()

# 1. Update EnsureLevel7Scene detection
old_detect = '''            // Detect legacy scene objects and self-heal automatically
            bool isOutdated = false;
            GameObject existingCanvas = GameObject.Find("Level7_Canvas");
            if (env != null)
            {
                if (env.transform.Find("CityBuildingsAndTrees") != null || env.transform.Find("RoadNetwork/Corner_NW_Pad") == null)
                {
                    isOutdated = true;
                }
            }
            if (existingCanvas != null && existingCanvas.transform.Find("CompletionOverlay") == null)
            {
                isOutdated = true;
            }'''

new_detect = '''            // Detect legacy scene objects and self-heal automatically
            bool isOutdated = false;
            GameObject existingCanvas = GameObject.Find("Level7_Canvas");
            if (env != null)
            {
                if (env.transform.Find("CityBuildingsAndTrees") != null 
                    || env.transform.Find("RoadNetwork/Corner_NW_Pad") == null
                    || env.transform.Find("RoadNetwork/Curbs") == null
                    || (existingCanvas != null && existingCanvas.transform.Find("DistractionCard_Shadow") != null))
                {
                    isOutdated = true;
                }
            }
            if (existingCanvas != null && (existingCanvas.transform.Find("CompletionOverlay") == null || existingCanvas.transform.Find("DistractionCard_Shadow") != null))
            {
                isOutdated = true;
            }'''

# Normalize newlines
def replace_chunk(source, old_s, new_s):
    # try direct replace
    if old_s in source:
        return source.replace(old_s, new_s)
    # try CRLF
    old_crlf = old_s.replace('\n', '\r\n')
    new_crlf = new_s.replace('\n', '\r\n')
    if old_crlf in source:
        return source.replace(old_crlf, new_crlf)
    # try collapsing empty lines
    import re
    def normalize_ws(s):
        lines = [line.strip() for line in s.strip().splitlines() if line.strip()]
        return '\n'.join(lines)
    print("Direct chunk match failed, trying normalized line match...")
    return source

# Let's do line-by-line replacement for accuracy
with open(bootstrap_path, 'r', encoding='utf-8') as f:
    lines = f.readlines()

# Part A: lines 90-116 (isOutdated)
idx_start_detect = None
idx_end_detect = None
for i, line in enumerate(lines):
    if '// Detect legacy scene objects and self-heal automatically' in line:
        idx_start_detect = i
        break

for i in range(idx_start_detect, idx_start_detect + 40):
    if 'if (isOutdated)' in lines[i]:
        idx_end_detect = i
        break

print(f"Detect block: {idx_start_detect+1} to {idx_end_detect+1}")
lines = lines[:idx_start_detect] + [new_detect + '\n\n'] + lines[idx_end_detect:]

# Part B: CreateRoadNetwork and CreateRoadSection and CreateAllCurbs
idx_start_roads = None
idx_end_roads = None
for i, line in enumerate(lines):
    if 'private static void CreateRoadNetwork(Transform env)' in line:
        idx_start_roads = i
        break

for i in range(idx_start_roads, len(lines)):
    if 'private static void CreateCurvedConnector(' in lines[i]:
        # Walk back to find the closing brace before CreateCurvedConnector
        for j in range(i-1, idx_start_roads, -1):
            if lines[j].strip() == '}':
                idx_end_roads = j + 1
                break
        break

print(f"Roads block: {idx_start_roads+1} to {idx_end_roads+1}")

new_roads_code = '''        private static void CreateRoadNetwork(Transform env)
        {
            Color roadCol = new Color(0.15f, 0.16f, 0.18f, 1f); // Rich dark asphalt
            Color curbCol = new Color(0.72f, 0.75f, 0.78f, 1f); // Raised concrete curbs
            Color yellowLineCol = new Color(1f, 0.88f, 0.20f, 0.95f); // Double yellow centerline
            Color grassCol = new Color(0.24f, 0.44f, 0.28f, 1f); // Park lawn

            // Ground base
            CreateWorldSprite(env, "GroundTerrain", Vector3.zero, new Vector3(180f, 130f, 1f), grassCol, -10);

            GameObject roads = FindOrCreateChild(env, "RoadNetwork");

            // 1. South Avenue (Horizontal: X=-35 to X=+35, Y=-20, width 7.2)
            CreateRoadSection(roads.transform, "Road_SouthAve_West", new Vector3(-17.5f, -20f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);
            CreateRoadSection(roads.transform, "Road_SouthAve_East", new Vector3(17.5f, -20f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);

            // 2. East Boulevard (Vertical: Y=-20 to Y=+20, X=+35, width 7.2)
            CreateRoadSection(roads.transform, "Road_EastBlvd", new Vector3(35f, 0f, 0f), new Vector2(7.2f, 40f), roadCol, yellowLineCol, false);

            // 3. North Avenue (Horizontal: X=-35 to X=+35, Y=+20, width 7.2)
            CreateRoadSection(roads.transform, "Road_NorthAve_West", new Vector3(-17.5f, 20f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);
            CreateRoadSection(roads.transform, "Road_NorthAve_East", new Vector3(17.5f, 20f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);

            // 4. Central Street (Vertical: Y=-20 to Y=+20, X=0, width 7.2)
            CreateRoadSection(roads.transform, "Road_CentralSt_South", new Vector3(0f, -10f, 0f), new Vector2(7.2f, 20f), roadCol, yellowLineCol, false);
            CreateRoadSection(roads.transform, "Road_CentralSt_North", new Vector3(0f, 10f, 0f), new Vector2(7.2f, 20f), roadCol, yellowLineCol, false);

            // 5. West Avenue (Vertical: Y=-20 to Y=+20, X=-35, width 7.2, length 40)
            CreateRoadSection(roads.transform, "Road_WestAve", new Vector3(-35f, 0f, 0f), new Vector2(7.2f, 40f), roadCol, yellowLineCol, false);

            // 6. Side Road (Horizontal: X=-35 to X=0, Y=0, width 7.2)
            CreateRoadSection(roads.transform, "Road_SideRoad", new Vector3(-17.5f, 0f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);

            // 7. Curved Park Way (from (-35, 5) curving gently to (-10, 20))
            CreateCurvedConnector(roads.transform, new Vector2(-35f, 5f), new Vector2(-10f, 20f), 7.2f, roadCol, curbCol, yellowLineCol);

            // 8. Junction Pads (Seamless asphalt junction squares with zero slicing curbs)
            CreateWorldSprite(roads.transform, "Junction_CentralS_Pad", new Vector3(0f, -20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_CentralN_Pad", new Vector3(0f, 20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_Center_Pad", new Vector3(0f, 0f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_WestSide_Pad", new Vector3(-35f, 0f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_CurveWest_Pad", new Vector3(-35f, 5f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_CurveNorth_Pad", new Vector3(-10f, 20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Corner_SE_Pad", new Vector3(35f, -20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Corner_NE_Pad", new Vector3(35f, 20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Corner_SW_Pad", new Vector3(-35f, -20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Corner_NW_Pad", new Vector3(-35f, 20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);

            // 9. All Road Curbs with zero overlap across intersections
            CreateAllCurbs(roads.transform, curbCol);
        }

        private static void AddCurbCollider(GameObject obj, Vector2 size)
        {
            if (obj == null) return;
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateRoadSection(Transform parent, string name, Vector3 pos, Vector2 size, Color roadCol, Color lineCol, bool isHorizontal)
        {
            GameObject seg = FindOrCreateChild(parent, name);
            seg.transform.position = pos;

            // Road surface
            CreateWorldSprite(seg.transform, "Asphalt", Vector3.zero, new Vector3(size.x, size.y, 1f), roadCol, 0);

            // Centerline dashes
            if (isHorizontal)
            {
                int dashes = Mathf.FloorToInt(size.x / 4.0f);
                for (int i = 0; i < dashes; i++)
                {
                    float x = -size.x * 0.5f + (i + 0.5f) * 4.0f;
                    CreateWorldSprite(seg.transform, $"Dash_{i}", new Vector3(x, 0f, 0f), new Vector3(1.8f, 0.22f, 1f), lineCol, 1);
                }
            }
            else
            {
                int dashes = Mathf.FloorToInt(size.y / 4.0f);
                for (int i = 0; i < dashes; i++)
                {
                    float y = -size.y * 0.5f + (i + 0.5f) * 4.0f;
                    CreateWorldSprite(seg.transform, $"Dash_{i}", new Vector3(0f, y, 0f), new Vector3(0.22f, 1.8f, 1f), lineCol, 1);
                }
            }
        }

        private static void CreateAllCurbs(Transform roads, Color curbCol)
        {
            GameObject curbsParent = FindOrCreateChild(roads, "Curbs");

            void MakeCurb(string name, Vector3 pos, Vector2 size)
            {
                GameObject curb = CreateWorldSprite(curbsParent.transform, name, pos, new Vector3(size.x, size.y, 1f), curbCol, 3);
                AddCurbCollider(curb, size);
            }

            // 1. South Avenue Curbs (Y = -20)
            MakeCurb("Curb_SouthAve_Top_West", new Vector3(-17.5f, -16.23f, 0f), new Vector2(27.8f, 0.35f));
            MakeCurb("Curb_SouthAve_Top_East", new Vector3(17.5f, -16.23f, 0f), new Vector2(27.8f, 0.35f));

            MakeCurb("Curb_SouthAve_Bottom_West", new Vector3(-17.5f, -23.77f, 0f), new Vector2(27.8f, 0.35f));
            MakeCurb("Curb_SouthAve_Bottom_East1", new Vector3(6.7f, -23.77f, 0f), new Vector2(6.2f, 0.35f));
            MakeCurb("Curb_SouthAve_Bottom_East2", new Vector3(25.8f, -23.77f, 0f), new Vector2(11.2f, 0.35f));

            // 2. North Avenue Curbs (Y = 20)
            MakeCurb("Curb_NorthAve_Top_West", new Vector3(-17.5f, 23.77f, 0f), new Vector2(27.8f, 0.35f));
            MakeCurb("Curb_NorthAve_Top_East", new Vector3(17.5f, 23.77f, 0f), new Vector2(27.8f, 0.35f));

            MakeCurb("Curb_NorthAve_Bottom_West1", new Vector3(-22.5f, 16.23f, 0f), new Vector2(17.8f, 0.35f));
            MakeCurb("Curb_NorthAve_Bottom_West2", new Vector3(-5.0f, 16.23f, 0f), new Vector2(2.8f, 0.35f));
            MakeCurb("Curb_NorthAve_Bottom_East", new Vector3(17.5f, 16.23f, 0f), new Vector2(27.8f, 0.35f));

            // 3. Central Street Curbs (X = 0)
            MakeCurb("Curb_CentralSt_Left_South", new Vector3(-3.77f, -10.0f, 0f), new Vector2(0.35f, 12.8f));
            MakeCurb("Curb_CentralSt_Right_South", new Vector3(3.77f, -10.0f, 0f), new Vector2(0.35f, 12.8f));
            MakeCurb("Curb_CentralSt_Left_North", new Vector3(-3.77f, 10.0f, 0f), new Vector2(0.35f, 12.8f));
            MakeCurb("Curb_CentralSt_Right_North", new Vector3(3.77f, 10.0f, 0f), new Vector2(0.35f, 12.8f));

            // 4. Side Road Curbs (Y = 0)
            MakeCurb("Curb_SideRoad_Top", new Vector3(-17.5f, 3.77f, 0f), new Vector2(27.8f, 0.35f));
            MakeCurb("Curb_SideRoad_Bottom", new Vector3(-17.5f, -3.77f, 0f), new Vector2(27.8f, 0.35f));

            // 5. West Avenue Curbs (X = -35)
            MakeCurb("Curb_WestAve_West_South", new Vector3(-38.77f, -15.7f, 0f), new Vector2(0.35f, 1.4f));
            MakeCurb("Curb_WestAve_West_North", new Vector3(-38.77f, 5.7f, 0f), new Vector2(0.35f, 21.4f));
            MakeCurb("Curb_WestAve_East_South", new Vector3(-31.23f, -10.0f, 0f), new Vector2(0.35f, 12.8f));
            MakeCurb("Curb_WestAve_East_North", new Vector3(-31.23f, 12.5f, 0f), new Vector2(0.35f, 7.8f));

            // 6. East Boulevard Curbs (X = 35)
            MakeCurb("Curb_EastBlvd_Left", new Vector3(31.23f, 0f, 0f), new Vector2(0.35f, 32.8f));
            MakeCurb("Curb_EastBlvd_Right", new Vector3(38.77f, 0f, 0f), new Vector2(0.35f, 32.8f));

            // 7. Outer Corner Perimeter Curbs
            MakeCurb("Corner_SE_CurbS", new Vector3(35f, -23.78f, 0f), new Vector2(7.4f, 0.35f));
            MakeCurb("Corner_SE_CurbE", new Vector3(38.78f, -20f, 0f), new Vector2(0.35f, 7.4f));

            MakeCurb("Corner_NE_CurbN", new Vector3(35f, 23.78f, 0f), new Vector2(7.4f, 0.35f));
            MakeCurb("Corner_NE_CurbE", new Vector3(38.78f, 20f, 0f), new Vector2(0.35f, 7.4f));

            MakeCurb("Corner_SW_CurbS", new Vector3(-35f, -23.78f, 0f), new Vector2(7.4f, 0.35f));
            MakeCurb("Corner_SW_CurbW", new Vector3(-38.78f, -20f, 0f), new Vector2(0.35f, 7.4f));

            MakeCurb("Corner_NW_CurbN", new Vector3(-35f, 23.78f, 0f), new Vector2(7.4f, 0.35f));
            MakeCurb("Corner_NW_CurbW", new Vector3(-38.78f, 20f, 0f), new Vector2(0.35f, 7.4f));
        }
'''

lines = lines[:idx_start_roads] + [new_roads_code + '\n\n'] + lines[idx_end_roads:]

# Part C: Update UI markers and DistractionCard
for i, line in enumerate(lines):
    if 'GameObject pMarker = CreateUIPanel(mapCont.transform, "PlayerMarker"' in line:
        lines[i] = '            GameObject pMarker = CreateUIPanel(mapCont.transform, "PlayerMarker", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f), ThemeColors.GoGreen);\n'
    if 'GameObject dMarker = CreateUIPanel(mapCont.transform, "DestMarker"' in line:
        lines[i] = '            GameObject dMarker = CreateUIPanel(mapCont.transform, "DestMarker", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f), ThemeColors.SunYellow);\n'

idx_dist_start = None
idx_dist_card = None
for i, line in enumerate(lines):
    if '// 7. Distraction Card' in line:
        idx_dist_start = i
        break

for i in range(idx_dist_start, idx_dist_start + 40):
    if 'GameObject distCard =' in lines[i]:
        idx_dist_card = i
        break

print(f"Distraction card header at {idx_dist_start+1}, card at {idx_dist_card+1}")

# Replace the shadow creation and card creation
# Find where Level7DistractionUI distUI = distCard.AddComponent is
idx_dist_ui = None
for i in range(idx_dist_card, idx_dist_card + 15):
    if 'Level7DistractionUI distUI = distCard.AddComponent' in lines[i]:
        idx_dist_ui = i
        break

new_dist_creation = '''            // 7. Distraction Card (Top-Right, below score card, clear of road)
            GameObject distCard = CreateUIPanel(canvasObj.transform, "DistractionCard", new Vector2(1f, 1f), new Vector2(-25f, -145f), new Vector2(380f, 160f), ThemeColors.SunYellow);
            distCard.GetComponent<Image>().sprite = cardSpr;
            Level7DistractionUI distUI = distCard.AddComponent<Level7DistractionUI>();

            // Internal shadow parented directly to distCard so it hides and animates with distCard
            GameObject distShadow = CreateUIPanel(distCard.transform, "Shadow", new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(380f, 160f), ThemeColors.Ink);
            distShadow.GetComponent<Image>().sprite = cardShadowSpr;
            distShadow.GetComponent<Image>().raycastTarget = false;
            distShadow.transform.SetAsFirstSibling();
'''

lines = lines[:idx_dist_start] + [new_dist_creation + '\n'] + lines[idx_dist_ui + 1:]

# Also set shownOffset and hiddenOffset on distUI
for i, line in enumerate(lines):
    if 'SetField(distUI, "countdownBar", timerBarImg);' in line:
        lines[i] = '''            SetField(distUI, "countdownBar", timerBarImg);
            SetField(distUI, "shownOffset", new Vector2(-25f, -145f));
            SetField(distUI, "hiddenOffset", new Vector2(450f, -145f));
'''
        break

with open(bootstrap_path, 'w', encoding='utf-8') as f:
    f.writelines(lines)

print("Level7Bootstrap.cs updated successfully!")
