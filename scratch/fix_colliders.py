import os

path = r'Assets/Scripts/Level9/Level9Bootstrap.cs'
with open(path, 'r', encoding='utf-8') as f:
    text = f.read()

# Normalize line endings to \n for matching
crlf = '\r\n' in text
text = text.replace('\r\n', '\n')

# 1. Roundabout collider
old_rb_col = """            // Central Island Solid Collider
            CircleCollider2D col = rb.AddComponent<CircleCollider2D>();
            col.radius = innerRadius;
            col.isTrigger = false;"""

new_rb_col = """            // Central Island Solid Collider (sized to monument so grass & inner curb do not snag car)
            CircleCollider2D col = rb.AddComponent<CircleCollider2D>();
            col.radius = innerRadius * 0.45f;
            col.isTrigger = false;"""

assert old_rb_col in text, "old_rb_col not found"
text = text.replace(old_rb_col, new_rb_col, 1)

# 2. Straight road corridors - remove curb BoxCollider2D
old_corridor = """            if (isVertical)
            {
                // Curbs on left and right
                float halfW = size.x * 0.5f;
                GameObject cLeft = CreateSprite(rd.transform, "CurbLeft", new Vector3(-halfW - 0.15f, 0f, 0f), new Vector3(0.3f, size.y, 1f), curbCol, 1, square);
                BoxCollider2D lCol = cLeft.AddComponent<BoxCollider2D>();
                lCol.size = new Vector2(0.3f, size.y);

                GameObject cRight = CreateSprite(rd.transform, "CurbRight", new Vector3(halfW + 0.15f, 0f, 0f), new Vector3(0.3f, size.y, 1f), curbCol, 1, square);
                BoxCollider2D rCol = cRight.AddComponent<BoxCollider2D>();
                rCol.size = new Vector2(0.3f, size.y);"""

new_corridor = """            if (isVertical)
            {
                // Curbs on left and right (visual only)
                float halfW = size.x * 0.5f;
                CreateSprite(rd.transform, "CurbLeft", new Vector3(-halfW - 0.15f, 0f, 0f), new Vector3(0.3f, size.y, 1f), curbCol, 1, square);
                CreateSprite(rd.transform, "CurbRight", new Vector3(halfW + 0.15f, 0f, 0f), new Vector3(0.3f, size.y, 1f), curbCol, 1, square);"""

assert old_corridor in text, "old_corridor not found"
text = text.replace(old_corridor, new_corridor, 1)

old_horiz = """                // Curbs on top and bottom
                float halfH = size.y * 0.5f;
                GameObject cTop = CreateSprite(rd.transform, "CurbTop", new Vector3(0f, halfH + 0.15f, 0f), new Vector3(size.x, 0.3f, 1f), curbCol, 1, square);
                BoxCollider2D tCol = cTop.AddComponent<BoxCollider2D>();
                tCol.size = new Vector2(size.x, 0.3f);

                GameObject cBot = CreateSprite(rd.transform, "CurbBottom", new Vector3(0f, -halfH - 0.15f, 0f), new Vector3(size.x, 0.3f, 1f), curbCol, 1, square);
                BoxCollider2D bCol = cBot.AddComponent<BoxCollider2D>();
                bCol.size = new Vector2(size.x, 0.3f);"""

new_horiz = """                // Curbs on top and bottom (visual only)
                float halfH = size.y * 0.5f;
                CreateSprite(rd.transform, "CurbTop", new Vector3(0f, halfH + 0.15f, 0f), new Vector3(size.x, 0.3f, 1f), curbCol, 1, square);
                CreateSprite(rd.transform, "CurbBottom", new Vector3(0f, -halfH - 0.15f, 0f), new Vector3(size.x, 0.3f, 1f), curbCol, 1, square);"""

assert old_horiz in text, "old_horiz not found"
text = text.replace(old_horiz, new_horiz, 1)

# 3. Curved road corridors - remove EdgeCollider2D
old_curved_col = """            // Smooth Edge Colliders along Inner and Outer curbs
            for (int i = 0; i <= sliceCount; i++)
            {
                float a = startAngleDeg + i * dAngle;
                float rad = a * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                innerPoints.Add(center + dir * (radius - halfW));
                outerPoints.Add(center + dir * (radius + halfW));
            }

            GameObject cInner = new GameObject("CurbInner_Col");
            cInner.transform.SetParent(rd.transform, false);
            cInner.transform.localPosition = Vector3.zero;
            EdgeCollider2D inCol = cInner.AddComponent<EdgeCollider2D>();
            inCol.points = innerPoints.ToArray();

            GameObject cOuter = new GameObject("CurbOuter_Col");
            cOuter.transform.SetParent(rd.transform, false);
            cOuter.transform.localPosition = Vector3.zero;
            EdgeCollider2D outCol = cOuter.AddComponent<EdgeCollider2D>();
            outCol.points = outerPoints.ToArray();"""

new_curved_col = """            // Curbs on curved corridor are visual only (no edge snags)"""

assert old_curved_col in text, "old_curved_col not found"
text = text.replace(old_curved_col, new_curved_col, 1)

# 4. Player car capsule collider
old_player_col = """            BoxCollider2D col = car.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.6f, 3.2f);"""

new_player_col = """            CapsuleCollider2D col = car.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.2f, 2.5f);
            col.direction = CapsuleDirection2D.Vertical;"""

assert old_player_col in text, "old_player_col not found"
text = text.replace(old_player_col, new_player_col, 1)

# 5. AI traffic vehicle capsule collider
old_ai_col = """            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.6f, 3.2f);
            col.isTrigger = false;"""

new_ai_col = """            CapsuleCollider2D col = obj.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.2f, 2.5f);
            col.direction = CapsuleDirection2D.Vertical;
            col.isTrigger = false;"""

assert old_ai_col in text, "old_ai_col not found"
text = text.replace(old_ai_col, new_ai_col, 1)

if crlf:
    text = text.replace('\n', '\r\n')

with open(path, 'w', encoding='utf-8') as f:
    f.write(text)

print('Level9Bootstrap.cs successfully updated!')
