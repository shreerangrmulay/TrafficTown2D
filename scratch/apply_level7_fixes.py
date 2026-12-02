import os

bootstrap_path = r'Assets/Scripts/Level7/Level7Bootstrap.cs'
with open(bootstrap_path, 'r', encoding='utf-8') as f:
    lines = f.readlines()

# 1. Update EnsureLevel7Scene detection
for i, line in enumerate(lines):
    if 'RoadNetwork/Curbs' in line:
        lines[i] = lines[i].replace('RoadNetwork/Curbs', 'RoadNetwork/Curbs_v6')
    if 'existingCanvas.transform.Find("CompletionOverlay") == null' in line:
        lines[i] = '            if (existingCanvas != null && (existingCanvas.transform.Find("CompletionOverlay") == null || existingCanvas.transform.Find("DistractionCard_Shadow") != null || existingCanvas.transform.Find("MiniMapPanel/MiniMapContent") == null))\n'

# 2. Update AddCurbCollider
for i, line in enumerate(lines):
    if 'private static void AddCurbCollider(GameObject obj, Vector2 size)' in line:
        for j in range(i, i+10):
            if 'col.size = size;' in lines[j]:
                lines[j] = '            col.size = Vector2.one;\n'
                print(f"Updated col.size = Vector2.one at line {j+1}")
                break
        break

# 3. Update Curbs container name in CreateAllCurbs
for i, line in enumerate(lines):
    if 'GameObject curbsParent = FindOrCreateChild(roads, "Curbs");' in line:
        lines[i] = '            GameObject curbsParent = FindOrCreateChild(roads, "Curbs_v6");\n'
        print(f"Updated Curbs_v6 at line {i+1}")
        break

# 4. Update MiniMapPanel creation
idx_map = None
for i, line in enumerate(lines):
    if '// 6. Minimap (Bottom-Right)' in line or '// 6. Mini-Map (Bottom-Right)' in line:
        idx_map = i
        break

if idx_map is not None:
    # Find where SetField(miniMap, "playerCar", playerCar); is
    idx_end_map = None
    for j in range(idx_map, idx_map + 60):
        if 'SetField(miniMap, "playerCar", playerCar);' in lines[j]:
            idx_end_map = j
            break
    
    if idx_end_map is not None:
        new_map_code = '''            // 6. Mini-Map (Bottom-Right) - Styled like Level 6
            GameObject mapShadow = CreateUIPanel(canvasObj.transform, "MiniMapPanel_Shadow", new Vector2(1f, 0f), new Vector2(-25f, 19f), new Vector2(220f, 160f), ThemeColors.Ink);
            mapShadow.GetComponent<Image>().sprite = cardShadowSpr;
            mapShadow.GetComponent<Image>().raycastTarget = false;

            GameObject mapObj = CreateUIPanel(canvasObj.transform, "MiniMapPanel", new Vector2(1f, 0f), new Vector2(-25f, 25f), new Vector2(220f, 160f), new Color(0.08f, 0.12f, 0.08f, 0.90f));
            mapObj.GetComponent<Image>().sprite = cardSpr;
            mapObj.AddComponent<RectMask2D>();

            Level7MiniMapController miniMap = mapObj.AddComponent<Level7MiniMapController>();
            SetField(miniMap, "mapRect", mapObj.GetComponent<RectTransform>());
            SetField(miniMap, "playerCar", playerCar);
            miniMap.EnsureHierarchyAndBlips();
            miniMap.BuildRoadsGraphic();
'''
        lines = lines[:idx_map] + [new_map_code + '\n'] + lines[idx_end_map + 1:]
        print(f"Replaced MiniMapPanel creation block between {idx_map+1} and {idx_end_map+1}")

with open(bootstrap_path, 'w', encoding='utf-8') as f:
    f.writelines(lines)

print("Level7Bootstrap.cs updated successfully.")

# 5. Update Level7Setup.cs AutoRunPrefKey
setup_path = r'Assets/Scripts/Editor/Level7Setup.cs'
with open(setup_path, 'r', encoding='utf-8') as f:
    setup_code = f.read()

setup_code = setup_code.replace('TrafficTown_Level7_AutoSetup_v5', 'TrafficTown_Level7_AutoSetup_v6')
setup_code = setup_code.replace('TrafficTown_Level7_AutoSetup_v4', 'TrafficTown_Level7_AutoSetup_v6')
setup_code = setup_code.replace('TrafficTown_Level7_AutoSetup_v3', 'TrafficTown_Level7_AutoSetup_v6')

with open(setup_path, 'w', encoding='utf-8') as f:
    f.write(setup_code)

print("Level7Setup.cs updated to v6 successfully.")
