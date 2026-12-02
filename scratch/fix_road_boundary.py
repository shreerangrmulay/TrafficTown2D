import os

# 1. Update RoadBoundaryKeeper.cs
path_rbk = r'Assets/Scripts/Player/RoadBoundaryKeeper.cs'
with open(path_rbk, 'r', encoding='utf-8') as f:
    text_rbk = f.read()

crlf_rbk = '\r\n' in text_rbk
text_rbk = text_rbk.replace('\r\n', '\n')

old_clamp9 = """        /// <summary>
        /// Level 9: Roundabout Rules.
        /// 3 interconnected roundabouts and corridors.
        /// </summary>
        private bool ClampLevel9(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)
        {
            // 1. South Approach Corridor (X: -1.7 to 4.9, Y: -21 to 0)
            if (pos.x >= -1.7f && pos.x <= 4.9f && pos.y >= -21.0f && pos.y <= 1.0f)
            {
                clamped = pos;
                return true;
            }

            // 2. Roundabout 1: Center (0, 0), radius 3.3 to 8.8
            float distR1 = pos.magnitude;
            if (distR1 >= 3.2f && distR1 <= 8.8f)
            {
                clamped = pos;
                return true;
            }

            // 3. Connecting Road 1: X: 0 to 42, Y: -3.2 to 3.2
            if (pos.x >= -0.5f && pos.x <= 42.5f && pos.y >= -3.2f && pos.y <= 3.2f)
            {
                clamped = pos;
                return true;
            }

            // 4. Roundabout 2: Center (42, 22), radius 4.0 to 10.3
            float distR2 = (pos - new Vector2(42f, 22f)).magnitude;
            if (distR2 >= 3.9f && distR2 <= 10.3f)
            {
                clamped = pos;
                return true;
            }

            // 5. Connecting Road 2: X: -1.7 to 45.2, Y: 20 to 74
            if (pos.x >= -2.0f && pos.x <= 45.2f && pos.y >= 20.0f && pos.y <= 74.0f)
            {
                // Can be either east side connecting or central connector
                if ((pos.x >= 38.6f && pos.x <= 45.2f) || (pos.x >= -2.0f && pos.x <= 5.0f && pos.y >= 50f))
                {
                    clamped = pos;
                    return true;
                }
            }

            // 6. Roundabout 3: Center (0, 72), radius 4.8 to 11.8
            float distR3 = (pos - new Vector2(0f, 72f)).magnitude;
            if (distR3 >= 4.7f && distR3 <= 11.8f)
            {
                clamped = pos;
                return true;
            }

            // 7. North Exit & Finish Corridor: X: -3.3 to 3.3, Y: 70 to 98
            if (pos.x >= -3.3f && pos.x <= 3.3f && pos.y >= 70.0f && pos.y <= 98.0f)
            {
                clamped = pos;
                return true;
            }

            // Outside valid road network!
            return false;
        }"""

new_clamp9 = """        /// <summary>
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

assert old_clamp9 in text_rbk, "old_clamp9 not found in RoadBoundaryKeeper.cs"
text_rbk = text_rbk.replace(old_clamp9, new_clamp9, 1)

if crlf_rbk:
    text_rbk = text_rbk.replace('\n', '\r\n')

with open(path_rbk, 'w', encoding='utf-8') as f:
    f.write(text_rbk)
print("RoadBoundaryKeeper.cs successfully updated!")

# 2. Update curved corridor rendering in Level9Bootstrap.cs
path_boot = r'Assets/Scripts/Level9/Level9Bootstrap.cs'
with open(path_boot, 'r', encoding='utf-8') as f:
    text_boot = f.read()

crlf_boot = '\r\n' in text_boot
text_boot = text_boot.replace('\r\n', '\n')

old_curved_render = """                float sliceLen = radius * Mathf.Abs(dAngle) * Mathf.Deg2Rad * overlapFactor;

                // 1. Shoulder (Layer -2)
                float shoulderSliceLen = (radius + 0.6f) * Mathf.Abs(dAngle) * Mathf.Deg2Rad * overlapFactor;
                Vector3 shoulderPos = center + dir * radius;
                CreateSprite(rd.transform, $"Shoulder_{i}", shoulderPos, new Vector3(shoulderSliceLen, width + 1.2f, 1f), shoulderCol, -2, square, rot);

                // 2. Asphalt (Layer 0)
                Vector3 asphaltPos = center + dir * radius;
                CreateSprite(rd.transform, $"Asphalt_{i}", asphaltPos, new Vector3(sliceLen, width, 1f), roadCol, 0, square, rot);

                // 3. Inner Curb (Layer 1)
                float rInner = radius - halfW - 0.15f;
                float innerSliceLen = Mathf.Max(0.2f, (radius - halfW) * Mathf.Abs(dAngle) * Mathf.Deg2Rad * overlapFactor);
                Vector3 innerPos = center + dir * rInner;
                CreateSprite(rd.transform, $"CurbInner_{i}", innerPos, new Vector3(innerSliceLen, 0.3f, 1f), curbCol, 1, square, rot);

                // 4. Outer Curb (Layer 1)
                float rOuter = radius + halfW + 0.15f;
                float outerSliceLen = (radius + halfW) * Mathf.Abs(dAngle) * Mathf.Deg2Rad * overlapFactor;
                Vector3 outerPos = center + dir * rOuter;
                CreateSprite(rd.transform, $"CurbOuter_{i}", outerPos, new Vector3(outerSliceLen, 0.3f, 1f), curbCol, 1, square, rot);"""

new_curved_render = """                float maxR = radius + halfW + 1.2f;
                float sliceLen = maxR * Mathf.Abs(dAngle) * Mathf.Deg2Rad * 1.35f;

                // 1. Shoulder (Layer -2)
                float shoulderSliceLen = (maxR + 1.5f) * Mathf.Abs(dAngle) * Mathf.Deg2Rad * 1.35f;
                Vector3 shoulderPos = center + dir * radius;
                CreateSprite(rd.transform, $"Shoulder_{i}", shoulderPos, new Vector3(shoulderSliceLen, width + 1.2f, 1f), shoulderCol, -2, square, rot);

                // 2. Asphalt (Layer 0)
                Vector3 asphaltPos = center + dir * radius;
                CreateSprite(rd.transform, $"Asphalt_{i}", asphaltPos, new Vector3(sliceLen, width, 1f), roadCol, 0, square, rot);

                // 3. Inner Curb (Layer 1)
                float rInner = radius - halfW - 0.15f;
                float innerSliceLen = Mathf.Max(0.4f, (radius - halfW) * Mathf.Abs(dAngle) * Mathf.Deg2Rad * 1.35f);
                Vector3 innerPos = center + dir * rInner;
                CreateSprite(rd.transform, $"CurbInner_{i}", innerPos, new Vector3(innerSliceLen, 0.3f, 1f), curbCol, 1, square, rot);

                // 4. Outer Curb (Layer 1)
                float rOuter = radius + halfW + 0.15f;
                float outerSliceLen = (radius + halfW + 0.3f) * Mathf.Abs(dAngle) * Mathf.Deg2Rad * 1.35f;
                Vector3 outerPos = center + dir * rOuter;
                CreateSprite(rd.transform, $"CurbOuter_{i}", outerPos, new Vector3(outerSliceLen, 0.3f, 1f), curbCol, 1, square, rot);"""

assert old_curved_render in text_boot, "old_curved_render not found in Level9Bootstrap.cs"
text_boot = text_boot.replace(old_curved_render, new_curved_render, 1)

if crlf_boot:
    text_boot = text_boot.replace('\n', '\r\n')

with open(path_boot, 'w', encoding='utf-8') as f:
    f.write(text_boot)
print("Level9Bootstrap.cs successfully updated!")
