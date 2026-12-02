with open(r'Assets/Scenes/Level9.unity', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Find all GameObjects, their Transforms, and their Colliders
go_map = {}
for m in re.finditer(r'--- !u!1 &(\d+)\nGameObject:.*?\n  m_Component:\n(.*?)\n  m_Layer: \d+\n  m_Name: ([^\n]+)', text, re.DOTALL):
    goid = m.group(1)
    comp_block = m.group(2)
    name = m.group(3)
    c_ids = re.findall(r'fileID: (\d+)', comp_block)
    go_map[goid] = {'name': name, 'comps': c_ids}

transforms = {}
for m in re.finditer(r'--- !u!4 &(\d+)\nTransform:.*?\n  m_GameObject: \{fileID: (\d+)\}.*?\n  m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^\}]+)\}.*?m_Father: \{fileID: (\d+)\}', text, re.DOTALL):
    tid = m.group(1)
    goid = m.group(2)
    pos = (float(m.group(3)), float(m.group(4)), float(m.group(5)))
    father = m.group(6)
    transforms[goid] = {'pos': pos, 'father': father}

# Compute world position for each GameObject
def get_world_pos(goid):
    pos = transforms.get(goid, {}).get('pos', (0,0,0))
    father_tid = transforms.get(goid, {}).get('father', '0')
    if father_tid != '0':
        # find father goid
        for fgid, fdata in transforms.items():
            # if this father is in go_map
            pass
    return pos

# Check every collider in the scene and print if it is near (42, 11)
for m in re.finditer(r'--- !u!(61|58|68|70) &(\d+)\n([A-Za-z0-9]+):.*?\n  m_GameObject: \{fileID: (\d+)\}(.*?)(?=\n--- |\Z)', text, re.DOTALL):
    ctype_num = m.group(1)
    cid = m.group(2)
    cname = m.group(3)
    goid = m.group(4)
    body = m.group(5)
    
    goname = go_map.get(goid, {}).get('name', 'Unknown')
    pos = transforms.get(goid, {}).get('pos', (0,0,0))
    
    # Check isTrigger
    is_trig = 'm_IsTrigger: 1' in body
    
    # Check size or radius
    size_m = re.search(r'm_Size: \{x: ([^,]+), y: ([^\}]+)\}', body)
    rad_m = re.search(r'm_Radius: ([^\n]+)', body)
    size_str = size_m.group(0) if size_m else (rad_m.group(0) if rad_m else '')
    
    print(f'{cname} on "{goname}" (pos={pos}, isTrigger={is_trig}, {size_str})')
