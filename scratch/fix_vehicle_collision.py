import os

# 1. Update RoundaboutTrafficVehicle.cs
path_vehicle = r'Assets/Scripts/Level9/RoundaboutTrafficVehicle.cs'
with open(path_vehicle, 'r', encoding='utf-8') as f:
    text_v = f.read()

crlf_v = '\r\n' in text_v
text_v = text_v.replace('\r\n', '\n')

old_v_body = """        private Rigidbody2D rb;
        private float currentSpeed;
        private SpriteRenderer spriteRenderer;

        public float CurrentSpeed => currentSpeed;
        public bool IsStopped => isStopped;
        public Vector2 ForwardVector => transform.up;"""

new_v_body = """        private Rigidbody2D rb;
        private float currentSpeed;
        private SpriteRenderer spriteRenderer;

        private static readonly List<RoundaboutTrafficVehicle> activeTraffic = new List<RoundaboutTrafficVehicle>();
        private static Level3.Level3PlayerCar cachedPlayerCar;

        public float CurrentSpeed => currentSpeed;
        public bool IsStopped => isStopped;
        public Vector2 ForwardVector => transform.up;

        private void OnEnable()
        {
            if (!activeTraffic.Contains(this))
                activeTraffic.Add(this);
        }

        private void OnDisable()
        {
            activeTraffic.Remove(this);
        }"""

assert old_v_body in text_v, "old_v_body not found"
text_v = text_v.replace(old_v_body, new_v_body, 1)

old_v_update = """            // Smooth speed adjustment
            float targetSpeed = obstacleAhead ? 0f : cruiseSpeed;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, (obstacleAhead ? 12f : 4f) * Time.deltaTime);
            isStopped = currentSpeed < 0.1f;"""

new_v_update = """            // Quick braking when obstacle detected, smooth acceleration when clear
            float targetSpeed = obstacleAhead ? 0f : cruiseSpeed;
            float accelDecel = obstacleAhead ? 25f : 5f;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, accelDecel * Time.deltaTime);
            isStopped = currentSpeed < 0.1f;"""

assert old_v_update in text_v, "old_v_update not found"
text_v = text_v.replace(old_v_update, new_v_update, 1)

old_v_check = """        private bool CheckObstacleAhead()
        {
            Vector2 origin = (Vector2)transform.position + (Vector2)transform.up * 1.2f;
            Vector2 dir = transform.up;

            RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, 0.65f, dir, safeFollowDistance, obstacleLayers);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.gameObject == gameObject) continue;

                // Ignore island colliders, curbs, or non-vehicle scenery
                if (col.name.Contains("Island") || col.name.Contains("Roundabout") || col.name.Contains("Road"))
                {
                    continue;
                }

                if (col.isTrigger)
                {
                    RoundaboutPedestrian ped = col.GetComponent<RoundaboutPedestrian>();
                    if (ped != null && ped.IsCrossing) return true;
                    continue;
                }

                // Check if obstacle is player car or another traffic vehicle
                if (col.CompareTag("Player") ||
                    col.GetComponent<Level3.Level3PlayerCar>() != null ||
                    col.GetComponent<RoundaboutTrafficVehicle>() != null)
                {
                    return true;
                }
            }

            // Also check for nearby crossing pedestrians within close radius
            Collider2D[] nearby = Physics2D.OverlapCircleAll(origin, 2.5f);
            foreach (var col in nearby)
            {
                if (col.gameObject == gameObject) continue;
                RoundaboutPedestrian ped = col.GetComponent<RoundaboutPedestrian>();
                if (ped != null && ped.IsCrossing)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player") || collision.gameObject.GetComponent<Level3.Level3PlayerCar>() != null)
            {
                if (Level9RoundaboutManager.Instance != null)
                {
                    Level9RoundaboutManager.Instance.RecordCollisionWithCar();
                }
            }
        }"""

new_v_check = """        private bool CheckObstacleAhead()
        {
            Vector2 currentPos = transform.position;
            Vector2 forwardDir = transform.up;

            // 1. Curve-aware proximity check to Player Car
            if (cachedPlayerCar == null)
            {
                cachedPlayerCar = UnityEngine.Object.FindAnyObjectByType<Level3.Level3PlayerCar>();
            }

            if (cachedPlayerCar != null)
            {
                Vector2 toPlayer = (Vector2)cachedPlayerCar.transform.position - currentPos;
                float distToPlayer = toPlayer.magnitude;
                if (distToPlayer < 7.0f)
                {
                    float forwardDot = Vector2.Dot(forwardDir, toPlayer / Mathf.Max(0.001f, distToPlayer));
                    // If player is ahead in the forward sector (curve-tolerant)
                    if (forwardDot > 0.05f)
                    {
                        if (distToPlayer < 2.8f)
                        {
                            currentSpeed = 0f;
                            isStopped = true;
                            return true;
                        }
                        return true;
                    }
                }
            }

            // 2. Curve-aware proximity check to other AI Traffic
            for (int i = 0; i < activeTraffic.Count; i++)
            {
                var other = activeTraffic[i];
                if (other == null || other == this) continue;

                Vector2 toOther = (Vector2)other.transform.position - currentPos;
                float distToOther = toOther.magnitude;
                if (distToOther < 6.5f)
                {
                    float forwardDot = Vector2.Dot(forwardDir, toOther / Mathf.Max(0.001f, distToOther));
                    if (forwardDot > 0.05f)
                    {
                        if (distToOther < 2.5f)
                        {
                            currentSpeed = 0f;
                            isStopped = true;
                            return true;
                        }
                        return true;
                    }
                }
            }

            // 3. Forward CircleCast for obstacles directly ahead
            Vector2 origin = currentPos + forwardDir * 1.2f;
            RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, 0.75f, forwardDir, safeFollowDistance, obstacleLayers);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.gameObject == gameObject) continue;

                if (col.name.Contains("Island") || col.name.Contains("Roundabout") || col.name.Contains("Road") || col.name.Contains("Curb"))
                {
                    continue;
                }

                if (col.isTrigger)
                {
                    RoundaboutPedestrian ped = col.GetComponent<RoundaboutPedestrian>();
                    if (ped != null && ped.IsCrossing) return true;
                    continue;
                }

                if (col.CompareTag("Player") ||
                    col.GetComponent<Level3.Level3PlayerCar>() != null ||
                    col.GetComponent<RoundaboutTrafficVehicle>() != null)
                {
                    return true;
                }
            }

            // 4. Nearby crossing pedestrians within close radius
            Collider2D[] nearby = Physics2D.OverlapCircleAll(origin, 3.0f);
            foreach (var col in nearby)
            {
                if (col == null || col.gameObject == gameObject) continue;
                RoundaboutPedestrian ped = col.GetComponent<RoundaboutPedestrian>();
                if (ped != null && ped.IsCrossing)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            // Collisions involving the player are handled centrally by Level9RoundaboutManager
            // to correctly verify collision direction and prevent penalizing the player when rear-ended.
        }"""

assert old_v_check in text_v, "old_v_check not found"
text_v = text_v.replace(old_v_check, new_v_check, 1)

if crlf_v:
    text_v = text_v.replace('\n', '\r\n')

with open(path_vehicle, 'w', encoding='utf-8') as f:
    f.write(text_v)
print("RoundaboutTrafficVehicle.cs successfully updated!")

# 2. Update Level9RoundaboutManager.cs
path_mgr = r'Assets/Scripts/Level9/Level9RoundaboutManager.cs'
with open(path_mgr, 'r', encoding='utf-8') as f:
    text_m = f.read()

crlf_m = '\r\n' in text_m
text_m = text_m.replace('\r\n', '\n')

old_m_col = """        private void OnCarCollided(Collision2D col)
        {
            if (collisionCooldown > 0f) return;
            collisionCooldown = 2.0f;

            int currentNum = missionController != null ? missionController.CurrentMissionNumber : 1;
            if (currentNum >= 1 && currentNum <= 5)
            {
                missionStatus[currentNum - 1] = 2;
                uiController?.SetMissionGoalStatus(2);
            }

            RecordMistake(20, "COLLISION! Watch road curbs and surrounding vehicles.");

            Level9CameraFollow camFollow = FindAnyObjectByType<Level9CameraFollow>();
            if (camFollow != null) camFollow.TriggerShake(0.3f, 0.35f);
        }"""

new_m_col = """        private void OnCarCollided(Collision2D col)
        {
            if (collisionCooldown > 0f) return;

            if (col != null && col.collider != null)
            {
                if (col.collider.isTrigger) return;

                // Ignore if an AI traffic car rear-ended the player from behind
                RoundaboutTrafficVehicle aiCar = col.collider.GetComponent<RoundaboutTrafficVehicle>() ?? col.gameObject.GetComponent<RoundaboutTrafficVehicle>();
                if (aiCar != null && playerCar != null)
                {
                    Vector2 toOther = (Vector2)(col.transform.position - playerCar.transform.position).normalized;
                    float forwardDot = Vector2.Dot(playerCar.transform.up, toOther);
                    if (forwardDot < -0.1f)
                    {
                        // Player was rear-ended by AI; do not penalize player
                        return;
                    }
                }
            }

            collisionCooldown = 2.0f;

            int currentNum = missionController != null ? missionController.CurrentMissionNumber : 1;
            if (currentNum >= 1 && currentNum <= 5)
            {
                missionStatus[currentNum - 1] = 2;
                uiController?.SetMissionGoalStatus(2);
            }

            RecordMistake(20, "COLLISION! Watch road curbs and surrounding vehicles.");

            Level9CameraFollow camFollow = FindAnyObjectByType<Level9CameraFollow>();
            if (camFollow != null) camFollow.TriggerShake(0.3f, 0.35f);
        }"""

assert old_m_col in text_m, "old_m_col not found"
text_m = text_m.replace(old_m_col, new_m_col, 1)

if crlf_m:
    text_m = text_m.replace('\n', '\r\n')

with open(path_mgr, 'w', encoding='utf-8') as f:
    f.write(text_m)
print("Level9RoundaboutManager.cs successfully updated!")

# 3. Update Level3PlayerCar.cs
path_car = r'Assets/Scripts/Level3/Level3PlayerCar.cs'
with open(path_car, 'r', encoding='utf-8') as f:
    text_c = f.read()

crlf_c = '\r\n' in text_c
text_c = text_c.replace('\r\n', '\n')

old_c_col = """        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collisionCooldown > 0f) return;
            collisionCooldown = 1.6f;

            // Reduce speed significantly upon collision
            forwardSpeed *= 0.2f;

            CarCollided?.Invoke(collision);
        }"""

new_c_col = """        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collisionCooldown > 0f) return;
            collisionCooldown = 0.8f;

            // Reduce speed moderately upon collision without stalling
            forwardSpeed *= 0.65f;

            CarCollided?.Invoke(collision);
        }"""

assert old_c_col in text_c, "old_c_col not found"
text_c = text_c.replace(old_c_col, new_c_col, 1)

if crlf_c:
    text_c = text_c.replace('\n', '\r\n')

with open(path_car, 'w', encoding='utf-8') as f:
    f.write(text_c)
print("Level3PlayerCar.cs successfully updated!")
