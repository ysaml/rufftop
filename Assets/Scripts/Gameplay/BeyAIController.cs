using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Beyblade AI Controller — rewritten from scratch.
/// 
/// Design principles:
///   1. Arena safety is NON-NEGOTIABLE — boundary avoidance always overrides everything.
///   2. Personalities change *how* the AI fights, not *whether* it stays alive.
///   3. Clean state machine with clear priorities.
///   4. Difficulty scales reaction speed and decision quality, not survival instinct.
/// </summary>
[RequireComponent(typeof(BeyMovement))]
public class BeyAIController : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  ENUMS
    // ──────────────────────────────────────────────

    public enum Personality
    {
        Berserker,   // Relentless aggression, dashes constantly, never backs down
        Guardian,    // Defensive wall, shields reactively, punishes mistakes
        Predator,    // Waits for openings, strikes with precision, kites weak targets
        Trickster,   // Unpredictable movement, constant repositioning, mind-games
    }

    public enum Difficulty
    {
        Easy,
        Medium,
        Hard,
        Expert,
    }

    public enum State
    {
        Survive,     // HIGHEST PRIORITY — avoid arena edge at all costs
        Engage,      // Move towards and attack a target
        Retreat,     // Back off to recover shield
        Roam,        // No target — patrol the arena
    }

    // ──────────────────────────────────────────────
    //  INSPECTOR
    // ──────────────────────────────────────────────

    [Header("Identity")]
    [SerializeField] private bool randomizeOnReset = true;
    [SerializeField] private Personality personality = Personality.Predator;
    [SerializeField] private Difficulty difficulty = Difficulty.Medium;

    [Header("Arena Safety")]
    [Tooltip("Radius of the playable arena (matches ArenaGenerator.arenaSize / 2)")]
    [SerializeField] private float arenaRadius = 5f;
    [Tooltip("Fraction of arena radius considered safe (0-1). AI starts correcting beyond this.")]
    [SerializeField, Range(0.5f, 0.95f)] private float safeZoneFraction = 0.75f;
    [Tooltip("Fraction of arena radius considered critical danger.")]
    [SerializeField, Range(0.8f, 1.0f)] private float dangerZoneFraction = 0.9f;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = false;

    // ──────────────────────────────────────────────
    //  DIFFICULTY-TUNED PARAMS (set in ApplyDifficulty)
    // ──────────────────────────────────────────────

    private float reactionTime;          // seconds before acting
    private float decisionInterval;      // how often to re-evaluate strategy
    private float dashAccuracy;          // 0-1, chance to dash at the right time
    private float shieldAccuracy;        // 0-1, chance to shield at the right time
    private float predictionSkill;       // 0-1, how well AI predicts enemy movement
    private float movementPrecision;     // 0-1, how clean the AI's pathing is
    private float arenaSenseMultiplier;  // scales how early the AI reacts to edges

    // ──────────────────────────────────────────────
    //  PERSONALITY-TUNED PARAMS (set in ApplyPersonality)
    // ──────────────────────────────────────────────

    private float engageRange;           // distance at which AI decides to attack
    private float retreatHealthFraction; // shield % below which AI retreats
    private float dashDesire;            // 0-1 base desire to dash in combat
    private float shieldDesire;          // 0-1 base desire to shield when threatened
    private float roamRadius;            // how far from center AI likes to roam
    private float strafeAmount;          // how much the AI circles vs charges
    private float directionNoiseScale;   // random jitter in movement (Trickster = high)

    // ──────────────────────────────────────────────
    //  RUNTIME STATE
    // ──────────────────────────────────────────────

    private BeyMovement bey;
    private State currentState = State.Roam;
    private BeyMovement target;
    private Vector3 moveGoal;
    private Vector3 smoothedDirection;

    private float decisionTimer;
    private float dashCooldownTimer;
    private float shieldCooldownTimer;
    private float strafeSide = 1f; // +1 or -1, flipped periodically
    private float strafeFlipTimer;

    // Arena center is assumed to be world origin or the "Arena" object
    private Vector3 arenaCenter;

    // Cached
    private readonly List<BeyMovement> opponents = new();

    // ──────────────────────────────────────────────
    //  LIFECYCLE
    // ──────────────────────────────────────────────

    void Awake()
    {
        bey = GetComponent<BeyMovement>();
    }

    void Start()
    {
        // Find arena center
        GameObject arena = GameObject.Find("Arena");
        arenaCenter = arena != null ? arena.transform.position : Vector3.zero;
        arenaCenter.y = 0f;

        // Try to read arena radius from ArenaGenerator
        ArenaGenerator gen = FindAnyObjectByType<ArenaGenerator>();
        if (gen != null)
        {
            // ArenaGenerator.arenaScale is the full diameter (e.g. 10 = -5 to +5)
            arenaRadius = gen.CurrentArenaScale / 2f;
        }
    }

    public void ResetAI()
    {
        if (randomizeOnReset)
        {
            personality = (Personality)Random.Range(0, System.Enum.GetValues(typeof(Personality)).Length);
            difficulty = (Difficulty)Random.Range(0, System.Enum.GetValues(typeof(Difficulty)).Length);
            InGameLogger.Instance?.Log($"AI [{bey.getBeyName}] → {personality} / {difficulty}");
        }

        ApplyDifficulty();
        ApplyPersonality();

        currentState = State.Roam;
        target = null;
        smoothedDirection = Vector3.forward;
        decisionTimer = 0f;
        dashCooldownTimer = 0f;
        shieldCooldownTimer = 0f;
        strafeSide = Random.value > 0.5f ? 1f : -1f;
        strafeFlipTimer = Random.Range(1f, 3f);
    }

    // ──────────────────────────────────────────────
    //  MAIN LOOP
    // ──────────────────────────────────────────────

    void Update()
    {
        if (bey.CurrentState != BeyState.Spinning) return;

        float dt = Time.deltaTime;
        decisionTimer -= dt;
        dashCooldownTimer -= dt;
        shieldCooldownTimer -= dt;
        strafeFlipTimer -= dt;

        if (strafeFlipTimer <= 0f)
        {
            strafeSide = -strafeSide;
            strafeFlipTimer = Random.Range(1.5f, 4f);
        }

        // ── 1. EVALUATE STATE (periodic) ──
        if (decisionTimer <= 0f)
        {
            decisionTimer = decisionInterval + Random.Range(-0.05f, 0.05f);
            EvaluateState();
        }

        // ── 2. ARENA SAFETY CHECK (every frame, always) ──
        // This can OVERRIDE the current state — survival is non-negotiable.
        float edgeDanger = GetEdgeDanger();
        if (edgeDanger > 0f)
        {
            currentState = State.Survive;
        }

        // ── 3. EXECUTE CURRENT STATE ──
        Vector3 desiredDir = currentState switch
        {
            State.Survive => ExecuteSurvive(edgeDanger),
            State.Engage  => ExecuteEngage(),
            State.Retreat => ExecuteRetreat(),
            State.Roam    => ExecuteRoam(),
            _             => Vector3.zero,
        };

        // ── 4. ABILITIES ──
        ExecuteAbilities();

        // ── 5. APPLY MOVEMENT ──
        ApplyMovement(desiredDir);
    }

    // ──────────────────────────────────────────────
    //  STATE EVALUATION
    // ──────────────────────────────────────────────

    private void EvaluateState()
    {
        // Arena safety is handled per-frame in Update(), not here.

        ScanOpponents();

        float healthFraction = bey.GetShieldBar / bey.GetMaxShieldBar();
        bool shieldBroken = bey.IsShieldBroken();

        // Should we retreat?
        if (shieldBroken || healthFraction < retreatHealthFraction)
        {
            currentState = State.Retreat;
            return;
        }

        // Do we have a valid target?
        target = PickTarget();

        if (target != null)
        {
            float dist = HorizontalDistance(transform.position, target.transform.position);
            if (dist < engageRange)
            {
                currentState = State.Engage;
                return;
            }
        }

        // Nothing urgent — roam
        currentState = State.Roam;
    }

    // ──────────────────────────────────────────────
    //  STATE EXECUTORS (each returns a desired world direction)
    // ──────────────────────────────────────────────

    /// <summary>
    /// SURVIVE: Sprint towards arena center. Strength scales with danger.
    /// This is the only state that ignores personality — every AI survives the same way.
    /// </summary>
    private Vector3 ExecuteSurvive(float danger)
    {
        Vector3 toCenter = (arenaCenter - transform.position);
        toCenter.y = 0f;

        // The more danger, the more direct the path (no noise, no strafe)
        // danger is 0..1 where 1 = at the edge
        return toCenter.normalized;
    }

    /// <summary>
    /// ENGAGE: Attack the current target. Personality shapes the approach.
    /// </summary>
    private Vector3 ExecuteEngage()
    {
        if (target == null) return ExecuteRoam();

        Vector3 toTarget = (target.transform.position - transform.position);
        toTarget.y = 0f;
        float dist = toTarget.magnitude;

        if (dist < 0.01f) return RandomHorizontalDir();

        Vector3 forward = toTarget / dist; // normalized
        Vector3 right = Vector3.Cross(Vector3.up, forward); // perpendicular

        // Predict target movement
        Vector3 prediction = Vector3.zero;
        if (predictionSkill > 0f && target.GetRigidbody != null)
        {
            Vector3 targetVel = target.GetRigidbody.linearVelocity;
            targetVel.y = 0f;
            prediction = targetVel * (0.3f * predictionSkill);
        }

        // Combine charge direction with strafe
        Vector3 chargeDir = (toTarget + prediction).normalized;
        Vector3 strafeDir = right * strafeSide;

        Vector3 desired = Vector3.Lerp(chargeDir, strafeDir, strafeAmount);

        // Add personality noise
        desired += RandomHorizontalDir() * (directionNoiseScale * 0.3f);

        return desired.normalized;
    }

    /// <summary>
    /// RETREAT: Move away from the nearest threat and towards center.
    /// </summary>
    private Vector3 ExecuteRetreat()
    {
        Vector3 retreatDir = Vector3.zero;

        if (target != null)
        {
            // Away from target
            Vector3 away = (transform.position - target.transform.position);
            away.y = 0f;
            retreatDir += away.normalized * 0.6f;
        }

        // Towards center (so we don't retreat off the edge)
        Vector3 toCenter = (arenaCenter - transform.position);
        toCenter.y = 0f;
        float distFromCenter = toCenter.magnitude;

        // The farther from center, the stronger the center pull while retreating
        float centerWeight = Mathf.InverseLerp(0f, arenaRadius * safeZoneFraction, distFromCenter);
        retreatDir += toCenter.normalized * Mathf.Lerp(0.4f, 1.0f, centerWeight);

        // Small strafe so we don't just go in a straight line (harder to predict)
        Vector3 right = Vector3.Cross(Vector3.up, retreatDir.normalized);
        retreatDir += right * strafeSide * 0.2f;

        return retreatDir.normalized;
    }

    /// <summary>
    /// ROAM: Patrol around the arena. Personality determines patrol style.
    /// </summary>
    private Vector3 ExecuteRoam()
    {
        // Pick a new goal if we're close to the current one or it's invalid
        float goalDist = HorizontalDistance(transform.position, moveGoal);
        if (goalDist < 1.5f || moveGoal == Vector3.zero)
        {
            moveGoal = GetRoamPoint();
        }

        Vector3 toGoal = (moveGoal - transform.position);
        toGoal.y = 0f;

        Vector3 desired = toGoal.normalized;
        desired += RandomHorizontalDir() * (directionNoiseScale * 0.15f);

        return desired.normalized;
    }

    // ──────────────────────────────────────────────
    //  ABILITIES
    // ──────────────────────────────────────────────

    private void ExecuteAbilities()
    {
        // Never use abilities while surviving the edge
        if (currentState == State.Survive) return;

        bool canDash = dashCooldownTimer <= 0f && bey.GetCurrentDashCooldown <= 0f;
        bool canShield = shieldCooldownTimer <= 0f && bey.GetCurrentShieldCooldown <= 0f;

        // ── SHIELD ──
        if (canShield && ShouldShield())
        {
            StartCoroutine(DelayedAction(() =>
            {
                bey.AIAttemptShield();
                shieldCooldownTimer = 0.5f; // AI internal cooldown to avoid spam
            }, reactionTime));
        }

        // ── DASH ──
        if (canDash && ShouldDash())
        {
            StartCoroutine(DelayedAction(() =>
            {
                bey.AIAttemptDash();
                dashCooldownTimer = 0.5f;
            }, reactionTime * 0.5f)); // dashes are more instinctive = faster
        }
    }

    private bool ShouldDash()
    {
        if (target == null) return false;

        float dist = HorizontalDistance(transform.position, target.transform.position);

        return personality switch
        {
            // Berserker: dash whenever remotely close
            Personality.Berserker => dist < engageRange * 0.8f && Random.value < dashDesire,

            // Guardian: dash only as a counter when enemy is very close
            Personality.Guardian => dist < engageRange * 0.35f && Random.value < dashDesire * 0.6f,

            // Predator: dash when lined up and at medium range for a precision strike
            Personality.Predator => dist < engageRange * 0.6f && dist > 2f && IsAlignedWithTarget(0.7f) && Random.value < dashDesire,

            // Trickster: dash unpredictably
            Personality.Trickster => dist < engageRange * 0.7f && Random.value < dashDesire * 0.5f,

            _ => false,
        };
    }

    private bool ShouldShield()
    {
        float healthFraction = bey.GetShieldBar / bey.GetMaxShieldBar();

        // Reactive shield: if we just took damage recently
        bool justHit = bey.IsInRecovery;

        return personality switch
        {
            // Berserker: rarely shields, only in emergencies
            Personality.Berserker => justHit && healthFraction < 0.25f && Random.value < shieldDesire,

            // Guardian: shields frequently and proactively
            Personality.Guardian => (justHit && Random.value < shieldDesire) ||
                                    (healthFraction < 0.5f && IsEnemyClose(4f) && Random.value < shieldDesire * 0.7f),

            // Predator: shields to survive and re-engage
            Personality.Predator => justHit && healthFraction < 0.4f && Random.value < shieldDesire,

            // Trickster: shields unpredictably, sometimes for no reason (mind games)
            Personality.Trickster => (justHit && Random.value < shieldDesire) ||
                                     (Random.value < 0.05f), // occasional random shield

            _ => false,
        };
    }

    // ──────────────────────────────────────────────
    //  MOVEMENT APPLICATION
    // ──────────────────────────────────────────────

    private void ApplyMovement(Vector3 desiredDir)
    {
        if (desiredDir.sqrMagnitude < 0.001f)
        {
            bey.SetMoveInput(Vector2.zero);
            return;
        }

        desiredDir.y = 0f;
        desiredDir.Normalize();

        // Smooth direction changes (lower precision = more wobble)
        float smoothSpeed = Mathf.Lerp(4f, 12f, movementPrecision);
        smoothedDirection = Vector3.Slerp(smoothedDirection, desiredDir, smoothSpeed * Time.deltaTime);
        smoothedDirection.Normalize();

        // Convert world direction to input Vector2
        Vector2 input = new Vector2(smoothedDirection.x, smoothedDirection.z);

        // Scale input magnitude: full speed in Survive/Engage, slower in Roam
        float inputMagnitude = currentState switch
        {
            State.Survive => 1f,
            State.Engage  => Mathf.Lerp(0.7f, 1f, dashDesire), // aggressive personalities push harder
            State.Retreat => 0.9f,
            State.Roam    => Mathf.Lerp(0.4f, 0.7f, movementPrecision),
            _             => 0.5f,
        };

        bey.SetMoveInput(input * inputMagnitude);
    }

    // ──────────────────────────────────────────────
    //  ARENA SAFETY
    // ──────────────────────────────────────────────

    /// <summary>
    /// Returns 0 if safe, 0..1 if in the warning/danger zone.
    /// This is checked EVERY FRAME and overrides all other states.
    /// </summary>
    private float GetEdgeDanger()
    {
        float dist = HorizontalDistance(transform.position, arenaCenter);
        float safeRadius = arenaRadius * safeZoneFraction * arenaSenseMultiplier;
        float dangerRadius = arenaRadius * dangerZoneFraction;

        if (dist <= safeRadius) return 0f;

        // Smoothly ramp up danger from safe edge to arena edge
        return Mathf.InverseLerp(safeRadius, dangerRadius, dist);
    }

    // ──────────────────────────────────────────────
    //  OPPONENT SCANNING & TARGETING
    // ──────────────────────────────────────────────

    private void ScanOpponents()
    {
        opponents.Clear();
        BeyMovement[] allBeys = FindObjectsByType<BeyMovement>(FindObjectsSortMode.None);
        foreach (var b in allBeys)
        {
            if (b != bey && b.CurrentState == BeyState.Spinning)
            {
                opponents.Add(b);
            }
        }
    }

    private BeyMovement PickTarget()
    {
        if (opponents.Count == 0) return null;

        return personality switch
        {
            // Berserker: always targets the closest enemy
            Personality.Berserker => GetClosestOpponent(),

            // Guardian: targets whoever is closest (reactive)
            Personality.Guardian => GetClosestOpponent(),

            // Predator: targets the weakest enemy (lowest shield)
            Personality.Predator => GetWeakestOpponent(),

            // Trickster: randomly switches targets to be unpredictable
            Personality.Trickster => Random.value < 0.3f ? GetRandomOpponent() : GetClosestOpponent(),

            _ => GetClosestOpponent(),
        };
    }

    private BeyMovement GetClosestOpponent()
    {
        BeyMovement closest = null;
        float closestDist = float.MaxValue;
        foreach (var opp in opponents)
        {
            float d = HorizontalDistance(transform.position, opp.transform.position);
            if (d < closestDist)
            {
                closestDist = d;
                closest = opp;
            }
        }
        return closest;
    }

    private BeyMovement GetWeakestOpponent()
    {
        BeyMovement weakest = null;
        float lowestShield = float.MaxValue;
        foreach (var opp in opponents)
        {
            if (opp.GetShieldBar < lowestShield)
            {
                lowestShield = opp.GetShieldBar;
                weakest = opp;
            }
        }
        return weakest;
    }

    private BeyMovement GetRandomOpponent()
    {
        if (opponents.Count == 0) return null;
        return opponents[Random.Range(0, opponents.Count)];
    }

    // ──────────────────────────────────────────────
    //  HELPERS
    // ──────────────────────────────────────────────

    private Vector3 GetRoamPoint()
    {
        // Pick a random point within the safe zone, biased towards center
        float maxRoam = Mathf.Min(roamRadius, arenaRadius * safeZoneFraction * 0.85f);
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float radius = Random.Range(1f, maxRoam);
        return arenaCenter + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
    }

    private bool IsAlignedWithTarget(float threshold)
    {
        if (target == null) return false;
        Vector3 toTarget = (target.transform.position - transform.position);
        toTarget.y = 0f;
        return Vector3.Dot(smoothedDirection, toTarget.normalized) > threshold;
    }

    private bool IsEnemyClose(float range)
    {
        foreach (var opp in opponents)
        {
            if (HorizontalDistance(transform.position, opp.transform.position) < range)
                return true;
        }
        return false;
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private static Vector3 RandomHorizontalDir()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
    }

    private IEnumerator DelayedAction(System.Action action, float delay)
    {
        float jitter = delay * 0.2f;
        yield return new WaitForSeconds(delay + Random.Range(-jitter, jitter));
        if (bey.CurrentState == BeyState.Spinning)
        {
            action?.Invoke();
        }
    }

    // ──────────────────────────────────────────────
    //  DIFFICULTY & PERSONALITY CONFIG
    // ──────────────────────────────────────────────

    private void ApplyDifficulty()
    {
        // t goes from 0 (Easy) to 1 (Expert)
        float t = difficulty switch
        {
            Difficulty.Easy   => 0f,
            Difficulty.Medium => 0.35f,
            Difficulty.Hard   => 0.7f,
            Difficulty.Expert => 1f,
            _ => 0.5f,
        };

        reactionTime         = Mathf.Lerp(0.55f, 0.08f, t);
        decisionInterval     = Mathf.Lerp(0.7f, 0.25f, t);
        dashAccuracy         = Mathf.Lerp(0.3f, 0.9f, t);
        shieldAccuracy       = Mathf.Lerp(0.25f, 0.85f, t);
        predictionSkill      = Mathf.Lerp(0f, 0.9f, t);
        movementPrecision    = Mathf.Lerp(0.3f, 0.95f, t);
        // CRITICAL: even Easy AI has decent arena sense to avoid falling
        arenaSenseMultiplier = Mathf.Lerp(0.85f, 1.0f, t);
    }

    private void ApplyPersonality()
    {
        switch (personality)
        {
            case Personality.Berserker:
                engageRange           = 12f;
                retreatHealthFraction = 0.1f;  // barely retreats
                dashDesire            = 0.85f * dashAccuracy;
                shieldDesire          = 0.2f * shieldAccuracy;
                roamRadius            = 6f;
                strafeAmount          = 0.1f;  // charges straight
                directionNoiseScale   = 0.1f;
                break;

            case Personality.Guardian:
                engageRange           = 7f;
                retreatHealthFraction = 0.45f; // retreats early to recover
                dashDesire            = 0.35f * dashAccuracy;
                shieldDesire          = 0.9f * shieldAccuracy;
                roamRadius            = 4f;    // stays near center
                strafeAmount          = 0.3f;
                directionNoiseScale   = 0.1f;
                break;

            case Personality.Predator:
                engageRange           = 10f;
                retreatHealthFraction = 0.3f;
                dashDesire            = 0.65f * dashAccuracy;
                shieldDesire          = 0.5f * shieldAccuracy;
                roamRadius            = 5f;
                strafeAmount          = 0.45f; // circles prey
                directionNoiseScale   = 0.05f; // precise
                break;

            case Personality.Trickster:
                engageRange           = 9f;
                retreatHealthFraction = 0.35f;
                dashDesire            = 0.5f * dashAccuracy;
                shieldDesire          = 0.55f * shieldAccuracy;
                roamRadius            = 6f;
                strafeAmount          = 0.5f;  // lots of lateral movement
                directionNoiseScale   = 0.4f;  // very unpredictable
                break;
        }
    }

    // ──────────────────────────────────────────────
    //  PUBLIC API
    // ──────────────────────────────────────────────

    public void SetPersonality(Personality p)
    {
        personality = p;
        ApplyPersonality();
    }

    public void SetDifficulty(Difficulty d)
    {
        difficulty = d;
        ApplyDifficulty();
        ApplyPersonality(); // re-apply because personality scales with difficulty
    }

    public Personality GetPersonality() => personality;
    public Difficulty GetDifficulty() => difficulty;
    public State GetCurrentState() => currentState;

    // ──────────────────────────────────────────────
    //  GIZMOS
    // ──────────────────────────────────────────────

    void OnDrawGizmos()
    {
        if (!showGizmos) return;

        Vector3 center = Application.isPlaying ? arenaCenter : transform.position;

        // Safe zone (green)
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        DrawCircle(center, arenaRadius * safeZoneFraction, 48);

        // Danger zone (yellow)
        Gizmos.color = new Color(1f, 1f, 0f, 0.4f);
        DrawCircle(center, arenaRadius * dangerZoneFraction, 48);

        // Arena edge (red)
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        DrawCircle(center, arenaRadius, 48);

        if (!Application.isPlaying) return;

        // Current target
        Gizmos.color = Color.red;
        if (target != null)
        {
            Gizmos.DrawLine(transform.position + Vector3.up * 0.5f, target.transform.position + Vector3.up * 0.5f);
        }

        // Move goal
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(moveGoal + Vector3.up * 0.2f, 0.3f);

        // State color indicator above the bey
        Gizmos.color = currentState switch
        {
            State.Survive => Color.red,
            State.Engage  => new Color(1f, 0.5f, 0f),
            State.Retreat => Color.blue,
            State.Roam    => Color.green,
            _             => Color.white,
        };
        Gizmos.DrawSphere(transform.position + Vector3.up * 2.5f, 0.2f);

        // Edge danger indicator
        float danger = GetEdgeDanger();
        if (danger > 0f)
        {
            Gizmos.color = Color.Lerp(Color.yellow, Color.red, danger);
            Gizmos.DrawWireSphere(transform.position, 1f + danger);
        }
    }

    private static void DrawCircle(Vector3 center, float radius, int segments)
    {
        float step = 2f * Mathf.PI / segments;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float angle = step * i;
            Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
