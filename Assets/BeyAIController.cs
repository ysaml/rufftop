using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// AI Controller for Beyblade movement and actions.
/// Provides human-like behavior including strategic positioning, defensive/offensive modes,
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
    
    // Cached components and data
    private Transform arenaCenter;
    private List<BeyMovement> enemies = new List<BeyMovement>();
    private BeyMovement closestEnemy;
    
    // Enums
    public enum AIPersonality
    {
        Aggressive,     // Constantly attacks, uses dash offensively
        Defensive,      // Keeps distance, shields often
        Balanced,       // Mix of both
        Adaptive        // Changes based on situation
    }

    public enum difficulty
    {
        Easy,
        Medium,
        Hard,
        Expert
    }
    
    private enum AIMode
    {
        Aggressive,     // Actively pursuing enemy
        Defensive,      // Keeping distance
        Evasive,        // Running away (low health)
        Positioning     // Moving to strategic position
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

        switch (aiDifficulty)
        {
            case difficulty.Easy:
                SetDifficulty(0.2f);
                break;
            case difficulty.Medium:
                SetDifficulty(0.5f);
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
        
        // Determine current mode based on health and personality
        float healthPercent = beyMovement.GetShieldBar() / beyMovement.GetMaxShieldBar();
        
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
                case AIPersonality.Defensive:
                    currentMode = AIMode.Defensive;
                    break;
                case AIPersonality.Balanced:
                    currentMode = Random.value > 0.5f ? AIMode.Aggressive : AIMode.Positioning;
                    break;
                case AIPersonality.Adaptive:
                    currentMode = AdaptMode();
                    break;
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
        float healthPercent = beyMovement.GetShieldBar() / beyMovement.GetMaxShieldBar();
        
        if (closestEnemy != null)
        {
            float enemyHealthPercent = closestEnemy.GetShieldBar() / closestEnemy.GetMaxShieldBar();
            float distanceToEnemy = Vector3.Distance(transform.position, closestEnemy.transform.position);
            
            // If we're stronger and close, be aggressive
            if (healthPercent > enemyHealthPercent && distanceToEnemy < aggressiveRange)
                return AIMode.Aggressive;
            
            // If we're weaker, be defensive
            if (healthPercent < enemyHealthPercent)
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
                    // Move away from enemy
                    Vector3 awayDirection = (transform.position - closestEnemy.transform.position).normalized;
                    currentTarget = transform.position + awayDirection * defensiveRange;
                    // Clamp to arena bounds
                    currentTarget = ClampToArena(currentTarget);
                }
                else
                {
                    currentTarget = GetRandomPositionInArena();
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
                float radius = Random.Range(5f, 12f);
                currentTarget = arenaCenter.position + new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius
                );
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
        
        // Add smoothing to direction changes (human-like)
        if (directionChangeTimer <= 0f)
        {
            moveDirection = Vector3.Lerp(moveDirection, desiredDirection, movementSmoothness);
            
            // Occasionally add slight randomness to movement (imperfect human control)
            if (Random.value < 0.1f)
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
        float healthPercent = beyMovement.GetShieldBar() / beyMovement.GetMaxShieldBar();
        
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
                }else if (closestEnemy != null && currentMode == AIMode.Defensive)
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
                if (Random.value < dashChanceWhenClose)
                {
                    StartCoroutine(DelayedAction(() => {
                        beyMovement.Dash();
                        lastDashTime = Time.time;
                    }, reactionTime * 0.5f)); // Faster reaction for offensive moves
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
        float radius = 12f; // Arena radius
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = Random.Range(3f, radius);
        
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
        float maxRadius = 15f;
        Vector3 offset = position - arenaCenter.position;
        offset.y = 0;
        
        if (offset.magnitude > maxRadius)
        {
            offset = offset.normalized * maxRadius;
        }
        
        return arenaCenter.position + offset;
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
    }
    
    void OnDrawGizmos()
    {
        if (!showDebugGizmos || !Application.isPlaying) return;
        
        // Draw current target
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(currentTarget, 0.5f);
        
        // Draw line to target
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, currentTarget);
        
        // Draw mode indicator
        Gizmos.color = currentMode switch
        {
            AIMode.Aggressive => Color.red,
            AIMode.Defensive => Color.blue,
            AIMode.Evasive => Color.magenta,
            AIMode.Positioning => Color.green,
            _ => Color.white
        };
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 2f, 0.3f);
    }
}
