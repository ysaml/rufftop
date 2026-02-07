using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// AI Controller for Beyblade movement and actions.
/// Provides human-like behavior including strategic positioning, tactical/offensive modes,
/// and reactive decision-making based on game state.
/// </summary>
[RequireComponent(typeof(BeyMovement))]
public class BeyAIController : MonoBehaviour
{
    [Header("AI Behavior Settings")]
    [SerializeField] private AIPersonality personality = AIPersonality.Balanced;
    [SerializeField] private difficulty aiDifficulty = difficulty.Medium;
    [SerializeField] private float reactionTime = 0.3f; // Time delay for AI reactions (simulates human reaction)
    [SerializeField] private float decisionUpdateInterval = 0.5f; // How often AI reconsiders its strategy
    
    [Header("Movement Settings")]
    [SerializeField] private float movementSmoothness = 0.7f; // How smooth AI movements are (0-1)
    [SerializeField] private float directionChangeDelay = 0.2f; // Delay before changing direction
    [SerializeField] private float targetUpdateRadius = 2f; // How close AI needs to get before picking new target
    
    [Header("Combat Settings")]
    [SerializeField] private float aggressiveRange = 8f; // Distance to engage enemies
    [SerializeField] private float defensiveRange = 12f; // Distance to keep when defending
    [SerializeField] private float shieldHealthThreshold = 0.4f; // Use shield below this health %
    [SerializeField] private float criticalHealthThreshold = 0.2f; // Panic mode below this %
    
    [Header("Arena Awareness Settings")]
    [SerializeField] private float arenaRadius = 15f; // Maximum arena radius
    [SerializeField] private float safeZoneRadius = 12f; // Safe zone radius
    [SerializeField] private float dangerZoneRadius = 14f; // Danger zone - start moving inward
    [SerializeField] private float boundaryAvoidanceStrength = 2f; // How strongly to avoid boundaries
    [SerializeField] private float centerPullStrength = 0.5f; // Gentle pull towards center
    
    [Header("Ability Usage")]
    [SerializeField] private float dashCooldownBuffer = 0.5f; // Extra time before using dash again
    [SerializeField] private float shieldCooldownBuffer = 0.5f; // Extra time before using shield again
    [SerializeField] private float dashChanceWhenClose = 0.7f; // Chance to dash when close to target
    [SerializeField] private float shieldChanceWhenHit = 0.6f; // Chance to shield after taking damage
    
    [Header("Debug")]
    [SerializeField] private bool showDebugGizmos = false;
    
    // Private state
    private BeyMovement beyMovement;
    private Vector3 currentTarget;
    private Vector3 moveDirection;
    private float decisionTimer;
    private float directionChangeTimer;
    private float lastDashTime;
    private float lastShieldTime;
    private float lastHealthCheck;
    private AIMode currentMode = AIMode.Aggressive;
    private bool isNearBoundary = false;
    private float distanceFromCenter;
    private Vector3 boundaryAvoidanceForce;
    private float arenaAwarenessLevel = 0.5f; // How well AI understands arena (difficulty-based)
    
    // Cached components and data
    private Transform arenaCenter;
    private List<BeyMovement> enemies = new List<BeyMovement>();
    private BeyMovement closestEnemy;
    
    // Enums
    public enum AIPersonality
    {
        Aggressive,     // Constantly attacks, uses dash offensively
        Tactical,       // Strategic positioning, opportunistic attacks, counter-attacks
        Balanced,       // Mix of both
        Adaptive,       // Changes based on situation
        Random          // Randomly selects one of the above
    }

    public enum difficulty
    {
        Easy,
        Medium,
        Hard,
        Expert,
        Random          // Randomly selects one of the above
    }
    
    private enum AIMode
    {
        Aggressive,     // Actively pursuing enemy
        Defensive,      // Keeping distance
        Evasive,        // Running away (low health)
        Positioning,    // Moving to strategic position
        BoundaryAvoidance // Actively avoiding arena edges
    }
    
    void Awake()
    {
        beyMovement = GetComponent<BeyMovement>();
    }
    
    void Start()
    {
        arenaCenter = GameObject.Find("Arena")?.transform ?? transform.parent;
        if (arenaCenter == null)
            arenaCenter = transform; // Fallback
        
        currentTarget = GetRandomPositionInArena();
        decisionTimer = decisionUpdateInterval;
        lastDashTime = -dashCooldownBuffer;
        lastShieldTime = -shieldCooldownBuffer;

    }

    public void ResetAI()
    {
        // Handle random personality selection
        if (personality == AIPersonality.Random)
        {
            AIPersonality[] personalityOptions = { AIPersonality.Aggressive, AIPersonality.Tactical, AIPersonality.Balanced, AIPersonality.Adaptive };
            personality = personalityOptions[Random.Range(0, personalityOptions.Length)];
            InGameLogger.Instance.Log($"AI randomly selected personality: {personality}");
        }

        // Handle random difficulty selection
        if (aiDifficulty == difficulty.Random)
        {
            difficulty[] difficultyOptions = { difficulty.Easy, difficulty.Medium, difficulty.Hard, difficulty.Expert };
            aiDifficulty = difficultyOptions[Random.Range(0, difficultyOptions.Length)];
            InGameLogger.Instance.Log($"AI randomly selected difficulty: {aiDifficulty}");
        }

        switch (aiDifficulty)
        {
            case difficulty.Easy:
                SetDifficulty(0.4f);
                break;
            case difficulty.Medium:
                SetDifficulty(0.6f);
                break;
            case difficulty.Hard:
                SetDifficulty(0.8f);
                break;
            case difficulty.Expert:
                SetDifficulty(1.0f);
                break;
        }
    }
    
    void Update()
    {
        if (beyMovement.GetState() != BeyState.Spinning) return;
        
        // Update decision-making
        decisionTimer -= Time.deltaTime;
        directionChangeTimer -= Time.deltaTime;
        
        // Check arena boundaries
        UpdateArenaAwareness();
        
        if (decisionTimer <= 0f)
        {
            UpdateAIDecision();
            decisionTimer = decisionUpdateInterval + Random.Range(-0.1f, 0.1f); // Add randomness
        }
        
        // Update movement
        UpdateAIMovement();
        
        // Check for ability usage
        UpdateAIAbilities();
    }
    
    /// <summary>
    /// Main decision-making logic. Determines AI mode and targets.
    /// </summary>
    private void UpdateAIDecision()
    {
        // Find all enemies
        FindEnemies();
        
        // Boundary avoidance takes priority over other modes
        if (isNearBoundary && arenaAwarenessLevel > 0.3f)
        {
            currentMode = AIMode.BoundaryAvoidance;
        }
        else
        {
            // Determine current mode based on health and personality
            float healthPercent = beyMovement.GetShieldBar / beyMovement.GetMaxShieldBar();
            
            if (healthPercent < criticalHealthThreshold)
            {
                currentMode = AIMode.Evasive;
            }
            else if (healthPercent < shieldHealthThreshold && personality != AIPersonality.Aggressive)
            {
                currentMode = AIMode.Defensive;
            }
            else
            {
                switch (personality)
                {
                    case AIPersonality.Aggressive:
                        currentMode = AIMode.Aggressive;
                        break;
                    case AIPersonality.Tactical:
                        // Tactical personality uses different modes based on situation
                        if (closestEnemy != null)
                        {
                            float distToEnemy = Vector3.Distance(transform.position, closestEnemy.transform.position);
                            float healthRatio = beyMovement.GetShieldBar / beyMovement.GetMaxShieldBar();
                            
                            // When healthy and enemy is at medium range, be aggressive
                            if (healthRatio > 0.6f && distToEnemy > 6f && distToEnemy < 10f)
                                currentMode = AIMode.Aggressive;
                            // When enemy is close, use positioning for counter-attacks
                            else if (distToEnemy < 6f)
                                currentMode = AIMode.Positioning;
                            // Otherwise, use defensive positioning to control space
                            else
                                currentMode = AIMode.Defensive;
                        }
                        else
                        {
                            currentMode = AIMode.Positioning;
                        }
                        break;
                    case AIPersonality.Balanced:
                        currentMode = Random.value > 0.5f ? AIMode.Aggressive : AIMode.Positioning;
                        break;
                    case AIPersonality.Adaptive:
                        currentMode = AdaptMode();
                        break;
                }
            }
        }
        
        // Choose target based on mode
        ChooseTarget();
    }
    
    /// <summary>
    /// Adaptive AI that changes strategy based on game state.
    /// </summary>
    private AIMode AdaptMode()
    {
        float healthPercent = beyMovement.GetShieldBar / beyMovement.GetMaxShieldBar();
        
        if (closestEnemy != null)
        {
            float enemyHealthPercent = closestEnemy.GetShieldBar / closestEnemy.GetMaxShieldBar();
            float distanceToEnemy = Vector3.Distance(transform.position, closestEnemy.transform.position);
            
            // Immediate reaction: If enemy is very close, become aggressive regardless of health
            if (distanceToEnemy < aggressiveRange * 0.6f)
                return AIMode.Aggressive;

            // If we're stronger and close, be aggressive
            if (healthPercent > enemyHealthPercent && distanceToEnemy < aggressiveRange)
                return AIMode.Aggressive;
            
            // If we're weaker, be defensive
            if (healthPercent <= enemyHealthPercent) // Changed < to <= to favor defense on equal health unless close
                return AIMode.Defensive;
        }
        
        // Default to positioning
        return AIMode.Positioning;
    }
    
    /// <summary>
    /// Finds all enemy beyblades in the arena.
    /// </summary>
    private void FindEnemies()
    {
        enemies.Clear();
        BeyMovement[] allBeys = FindObjectsByType<BeyMovement>(FindObjectsSortMode.None);
        
        float closestDistance = float.MaxValue;
        closestEnemy = null;
        
        foreach (var bey in allBeys)
        {
            if (bey != beyMovement && bey.GetState() == BeyState.Spinning)
            {
                enemies.Add(bey);
                
                float distance = Vector3.Distance(transform.position, bey.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestEnemy = bey;
                }
            }
        }
    }
    
    /// <summary>
    /// Chooses a target position based on current AI mode.
    /// </summary>
    private void ChooseTarget()
    {
        switch (currentMode)
        {
            case AIMode.Aggressive:
                if (closestEnemy != null)
                {
                    // Target slightly ahead of enemy's position (prediction)
                    Vector3 enemyVelocity = closestEnemy.GetRigidbody.linearVelocity;
                    currentTarget = closestEnemy.transform.position + enemyVelocity * 0.3f;
                }
                else
                {
                    currentTarget = arenaCenter.position;
                }
                break;
                
            case AIMode.Defensive:
                if (closestEnemy != null)
                {
                    // Tactical defensive positioning - control space and look for openings
                    float preferredRadius = safeZoneRadius * 0.7f; // Stay a bit further out
                    float distToCenter = Vector3.Distance(transform.position, arenaCenter.position);
                    float distToEnemy = Vector3.Distance(transform.position, closestEnemy.transform.position);
                    
                    Vector3 enemyVelocity = closestEnemy.GetComponent<Rigidbody>().linearVelocity;
                    Vector3 predictedEnemyPos = closestEnemy.transform.position + enemyVelocity * 0.5f;
                    
                    // Create a strategic position that:
                    // 1. Maintains optimal distance
                    // 2. Positions for potential counter-attacks
                    // 3. Controls center space
                    Vector3 toEnemy = (predictedEnemyPos - transform.position).normalized;
                    Vector3 perpendicular = Vector3.Cross(toEnemy, Vector3.up).normalized;
                    
                    // Choose left or right based on arena position and enemy movement
                    if (Vector3.Dot(enemyVelocity.normalized, perpendicular) > 0)
                        perpendicular = -perpendicular; // Move opposite to enemy's lateral movement
                    
                    // Strategic positioning: stay at optimal range while controlling angles
                    Vector3 optimalPosition = transform.position + (-toEnemy * 2f) + (perpendicular * 4f);
                    
                    // Bias towards center control
                    optimalPosition += (arenaCenter.position - transform.position).normalized * 2f;
                    
                    currentTarget = optimalPosition;
                    
                    // Clamp to arena bounds while maintaining tactical advantage
                    Vector3 offset = currentTarget - arenaCenter.position;
                    offset.y = 0;
                    if (offset.magnitude > preferredRadius)
                    {
                        currentTarget = arenaCenter.position + offset.normalized * preferredRadius;
                    }
                }
                else
                {
                    // When no enemy, take center control
                    currentTarget = arenaCenter.position + Vector3.forward * 3f;
                }
                break;
                
            case AIMode.Evasive:
                // Run to arena edge, away from center and enemies
                Vector3 awayFromCenter = (transform.position - arenaCenter.position).normalized;
                currentTarget = arenaCenter.position + awayFromCenter * 15f;
                currentTarget = ClampToArena(currentTarget);
                break;
                
            case AIMode.Positioning:
                // Move to a strategic position (circular pattern around center)
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float radius = Random.Range(5f, safeZoneRadius * 0.8f);
                currentTarget = arenaCenter.position + new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius
                );
                break;
                
            case AIMode.BoundaryAvoidance:
                // Move towards center with some strategic positioning
                Vector3 toCenter = (arenaCenter.position - transform.position).normalized;
                float strategicRadius = safeZoneRadius * 0.7f;
                
                // Add some tactical positioning even while retreating
                if (closestEnemy != null && arenaAwarenessLevel > 0.6f)
                {
                    Vector3 enemyDirection = (closestEnemy.transform.position - arenaCenter.position).normalized;
                    Vector3 perpendicularDirection = Vector3.Cross(enemyDirection, Vector3.up).normalized;
                    toCenter += perpendicularDirection * 0.5f; // Move perpendicular to enemy
                }
                
                currentTarget = arenaCenter.position + toCenter * strategicRadius;
                break;
        }
        
        // Check if we've reached our target
        if (Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z), 
                            new Vector3(currentTarget.x, 0, currentTarget.z)) < targetUpdateRadius)
        {
            if (currentMode == AIMode.Positioning || currentMode == AIMode.Defensive)
            {
                currentTarget = GetRandomPositionInArena();
            }
        }
    }
    
    /// <summary>
    /// Updates AI movement with human-like smoothness and delays.
    /// </summary>
    private void UpdateAIMovement()
    {
        Vector3 desiredDirection = (currentTarget - transform.position).normalized;
        desiredDirection.y = 0;
        
        // Apply boundary avoidance force
        desiredDirection += boundaryAvoidanceForce;
        desiredDirection.Normalize();
        
        // Add smoothing to direction changes (human-like)
        if (directionChangeTimer <= 0f)
        {
            moveDirection = Vector3.Lerp(moveDirection, desiredDirection, movementSmoothness);
            
            // Reduce randomness when near boundaries (higher difficulty AI is more focused)
            float randomnessChance = isNearBoundary ? 0.05f * (1f - arenaAwarenessLevel) : 0.1f;
            if (Random.value < randomnessChance)
            {
                Vector3 randomOffset = new Vector3(
                    Random.Range(-0.3f, 0.3f),
                    0f,
                    Random.Range(-0.3f, 0.3f)
                );
                moveDirection += randomOffset;
                moveDirection.Normalize();
            }
            
            directionChangeTimer = directionChangeDelay;
        }
        
        // Simulate input by directly calling the movement through reflection or public method
        // Since OnMove requires InputValue, we'll use a different approach
        SimulateMovementInput(moveDirection);
    }
    
    /// <summary>
    /// Simulates movement input for the AI.
    /// </summary>
    private void SimulateMovementInput(Vector3 direction)
    {
        // Use the new public method to set movement input
        Vector2 input = new Vector2(direction.x, direction.z);
        beyMovement.SetMoveInput(input);
    }
    
    /// <summary>
    /// Updates AI ability usage (Dash and Shield).
    /// </summary>
    private void UpdateAIAbilities()
    {
        float healthPercent = beyMovement.GetShieldBar / beyMovement.GetMaxShieldBar();
        
        // Shield logic - use when health is low or after taking damage
        if (healthPercent < shieldHealthThreshold)
        {
            float timeSinceLastShield = Time.time - lastShieldTime;
            if (timeSinceLastShield > beyMovement.GetCurrentShieldCooldown + shieldCooldownBuffer)
            {
                // React with delay (human reaction time)
                if (Random.value < shieldChanceWhenHit)
                {
                    StartCoroutine(DelayedAction(() => {
                        beyMovement.Shield();
                        lastShieldTime = Time.time;
                    }, reactionTime));
                }else if (closestEnemy != null && (currentMode == AIMode.Defensive || personality == AIPersonality.Tactical))
                {   
                    float distanceToEnemy = Vector3.Distance(transform.position, closestEnemy.transform.position);
                    if (distanceToEnemy < 0.2f)
                    {
                        StartCoroutine(DelayedAction(() => {
                            beyMovement.Shield();
                            lastShieldTime = Time.time;
                        }, reactionTime * 0.5f)); // Faster reaction for offensive moves
                    }
                    
                }
            }
        }
        
        // Dash logic - use when in aggressive mode and close to enemy
        if (closestEnemy != null && currentMode == AIMode.Aggressive)
        {
            float distanceToEnemy = Vector3.Distance(transform.position, closestEnemy.transform.position);
            float timeSinceLastDash = Time.time - lastDashTime;
            
            if (distanceToEnemy < aggressiveRange && timeSinceLastDash > beyMovement.GetCurrentDashCooldown + dashCooldownBuffer)
            {
                // For Adaptive AI, if very close, force attack (more combative)
                bool isEmergencyAttack = (personality == AIPersonality.Adaptive && distanceToEnemy < aggressiveRange * 0.5f);
                
                if (isEmergencyAttack || Random.value < dashChanceWhenClose)
                {
                    float delay = isEmergencyAttack ? 0.05f : reactionTime * 0.5f; // Almost instant if emergency
                    
                    StartCoroutine(DelayedAction(() => {
                        beyMovement.Dash();
                        lastDashTime = Time.time;
                    }, delay)); 
                }
            }
        }
        
        // Evasive dash - dash away when in evasive mode
        if (currentMode == AIMode.Evasive)
        {
            float timeSinceLastDash = Time.time - lastDashTime;
            if (timeSinceLastDash > beyMovement.GetCurrentDashCooldown + dashCooldownBuffer)
            {
                if (Random.value < 0.4f)
                {
                    StartCoroutine(DelayedAction(() => {
                        beyMovement.Dash();
                        lastDashTime = Time.time;
                    }, reactionTime));
                }
            }
        }
    }
    
    /// <summary>
    /// Executes an action after a delay (simulates human reaction time).
    /// </summary>
    private IEnumerator DelayedAction(System.Action action, float delay)
    {
        yield return new WaitForSeconds(delay + Random.Range(-0.1f, 0.1f));
        action?.Invoke();
    }
    
    /// <summary>
    /// Gets a random position within the arena bounds.
    /// </summary>
    private Vector3 GetRandomPositionInArena()
    {
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = Random.Range(3f, safeZoneRadius * arenaAwarenessLevel);
        
        return arenaCenter.position + new Vector3(
            Mathf.Cos(angle) * distance,
            0f,
            Mathf.Sin(angle) * distance
        );
    }
    
    /// <summary>
    /// Clamps a position to stay within arena bounds.
    /// </summary>
    private Vector3 ClampToArena(Vector3 position)
    {
        Vector3 offset = position - arenaCenter.position;
        offset.y = 0;
        
        if (offset.magnitude > arenaRadius)
        {
            offset = offset.normalized * arenaRadius;
        }
        
        return arenaCenter.position + offset;
    }
    
    /// <summary>
    /// Updates arena boundary awareness and calculates avoidance forces.
    /// </summary>
    private void UpdateArenaAwareness()
    {
        distanceFromCenter = Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z), 
                                            new Vector3(arenaCenter.position.x, 0, arenaCenter.position.z));
        
        // Check if we're near the boundary
        isNearBoundary = distanceFromCenter > dangerZoneRadius;
        
        // Calculate boundary avoidance force
        boundaryAvoidanceForce = Vector3.zero;
        
        if (distanceFromCenter > safeZoneRadius)
        {
            // Calculate force towards center
            Vector3 toCenter = (arenaCenter.position - transform.position).normalized;
            toCenter.y = 0;
            
            // Strength increases as we get closer to boundary
            float avoidanceIntensity = Mathf.InverseLerp(safeZoneRadius, arenaRadius, distanceFromCenter);
            avoidanceIntensity = Mathf.Pow(avoidanceIntensity, 2f); // Exponential increase for urgency
            
            boundaryAvoidanceForce = toCenter * boundaryAvoidanceStrength * avoidanceIntensity * arenaAwarenessLevel;
        }
        else if (distanceFromCenter < 3f) // Too close to center
        {
            // Small outward force to avoid clustering at center
            Vector3 fromCenter = (transform.position - arenaCenter.position).normalized;
            fromCenter.y = 0;
            boundaryAvoidanceForce = fromCenter * centerPullStrength * 0.3f;
        }
    }
    
    /// <summary>
    /// Public method to set AI personality at runtime.
    /// </summary>
    public void SetPersonality(AIPersonality newPersonality)
    {
        personality = newPersonality;
    }
    
    /// <summary>
    /// Public method to adjust AI difficulty.
    /// </summary>
    public void SetDifficulty(float difficulty)
    {
        // difficulty from 0 (easy) to 1 (hard)
        reactionTime = Mathf.Lerp(0.6f, 0.1f, difficulty);
        decisionUpdateInterval = Mathf.Lerp(0.8f, 0.3f, difficulty);
        dashChanceWhenClose = Mathf.Lerp(0.3f, 0.8f, difficulty);
        shieldChanceWhenHit = Mathf.Lerp(0.3f, 0.8f, difficulty);
        
        // Arena awareness improves with difficulty
        arenaAwarenessLevel = Mathf.Lerp(0.2f, 1.0f, difficulty);
        boundaryAvoidanceStrength = Mathf.Lerp(1.0f, 3.0f, difficulty);
        centerPullStrength = Mathf.Lerp(0.2f, 0.8f, difficulty);
        
        // Adjust arena safety zones based on difficulty
        safeZoneRadius = Mathf.Lerp(10f, 12f, difficulty);
        dangerZoneRadius = Mathf.Lerp(13f, 14f, difficulty);
    }
    
    void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;
        
        if (arenaCenter != null)
        {
            // Draw arena zones
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(arenaCenter.position, safeZoneRadius);
            
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(arenaCenter.position, dangerZoneRadius);
            
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(arenaCenter.position, arenaRadius);
        }
        
        if (!Application.isPlaying) return;
        
        // Draw current target
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(currentTarget, 0.5f);
        
        // Draw line to target
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, currentTarget);
        
        // Draw boundary avoidance force
        if (boundaryAvoidanceForce.magnitude > 0.1f)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, boundaryAvoidanceForce * 2f);
        }
        
        // Draw mode indicator
        Gizmos.color = currentMode switch
        {
            AIMode.Aggressive => Color.red,
            AIMode.Defensive => Color.blue,
            AIMode.Evasive => Color.magenta,
            AIMode.Positioning => Color.green,
            AIMode.BoundaryAvoidance => Color.cyan,
            _ => Color.white
        };
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 2f, 0.3f);
        
        // Show boundary warning
        if (isNearBoundary)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 3f, Vector3.one * 0.5f);
        }
    }
}
