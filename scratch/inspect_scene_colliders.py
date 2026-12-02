with open(r'Assets/Scenes/Level9.unity', 'r', encoding='utf-8') as f:
    text = f.read()

import re

go_map = {}
transforms = {}

for m in re.finditer(r'--- !u!1 &(\d+)\nGameObject:.*?\n  m_Component:\n(.*?)\n  m_Layer: \d+\n  m_Name: ([^\n]+)', text, re.DOTALL):
    goid = m.group(1)
    comp_block = m.group(2)
    name = m.group(3)
    c_ids = re.findall(r'fileID: (\d+)', comp_block)
    go_map[goid] = {'name': name, 'comps': c_ids}

for m in re.finditer(r'--- !u!4 &(\d+)\nTransform:.*?\n  m_GameObject: \{fileID: (\d+)\}.*?\n  m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^\}]+)\}', text, re.DOTALL):
    tid = m.group(1)
    goid = m.group(2)
    pos = (float(m.group(3)), float(m.group(4)), float(m.group(5)))
    transforms[goid] = pos

for code, cname in [(61, 'BoxCollider2D'), (58, 'CircleCollider2D'), (70, 'CapsuleCollider2D')]:
    for m in re.finditer(rf'--- !u!{code} &(\d+)\n{cname}:.*?\n  m_GameObject: \{{fileID: (\d+)\}}.*?\n  m_IsTrigger: (\d+)', text, re.DOTALL):
        cid = m.group(1)
        goid = m.group(2)
        is_trig = m.group(3) == '1'
        goname = go_map.get(goid, {}).get('name', 'Unknown')
        pos = transforms.get(goid, (0, 0, 0))
        print(f'{cname}: id={cid}, GO="{goname}", pos={pos}, isTrigger={is_trig}')
