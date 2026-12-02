using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Defines the behavioral states of the monster's finite state machine.
/// </summary>
public enum MonsterState
{
    Idle,
    Patrolling,
    Chasing,
    Attacking
}

/// <summary>
/// Controls monster navigation, player detection (sight and hearing),
/// chasing, melee attacking, and audio feedback in Endless Maze.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(AudioSource))]
public class MonsterAI : MonoBehaviour
{
    private const float IdleTransitionDelay = 0.5f;
    private const float ChaseDestinationUpdateInterval = 0.2f;
    private const float PatrolArrivalThreshold = 0.5f;
    private const float EyeHeightOffset = 1.4f;
    private const float TargetHeightOffset = 1.0f;

    [Header("Movement")]
    [Tooltip("Movement speed while patrolling the maze.")]
    [SerializeField] private float patrolSpeed = 3f;

    [Tooltip("Movement speed while actively chasing the player.")]
    [SerializeField] private float chaseSpeed = 6f;

    [Tooltip("Seconds to wait at a patrol waypoint before selecting a new destination.")]
    [SerializeField] private float patrolWaitTime = 3f;

    [Header("Detection")]
    [Tooltip("Maximum vision distance for detecting the player.")]
    [SerializeField] private float detectionRange = 15f;

    [Tooltip("Field-of-view cone angle in degrees for vision checks.")]
    [SerializeField] private float detectionAngle = 120f;

    [Tooltip("Omnidirectional radius within which the monster always detects the player.")]
    [SerializeField] private float hearingRange = 8f;

    [Tooltip("Distance beyond which the monster loses sight/aggro of the player and returns to patrolling.")]
    [SerializeField] private float losePlayerRange = 25f;

    [Tooltip("Layer mask of walls and obstacles that block monster line of sight.")]
    [SerializeField] private LayerMask obstacleMask;

    [Header("Combat")]
    [Tooltip("Distance within which the monster stops and attacks the player.")]
    [SerializeField] private float attackRange = 2f;

    [Tooltip("Damage dealt to the player per attack.")]
    [SerializeField] private float attackDamage = 20f;

    [Tooltip("Cooldown in seconds between consecutive attacks.")]
    [SerializeField] private float attackCooldown = 1.5f;

    [Header("Audio")]
    [Tooltip("Ambient breathing/groaning clips played periodically while patrolling.")]
    [SerializeField] private AudioClip[] ambientSounds;

    [Tooltip("Audio clip played while chasing the player.")]
    [SerializeField] private AudioClip chaseSound;

    [Tooltip("One-shot audio clip played when attacking the player.")]
    [SerializeField] private AudioClip attackSound;

    [Tooltip("Interval in seconds between ambient sounds while patrolling.")]
    [SerializeField] private float ambientSoundInterval = 5f;

    private NavMeshAgent _agent;
    private Transform _player;
    private PlayerHealth _playerHealth;
    private MonsterState _currentState = MonsterState.Idle;
    private AudioSource _audioSource;

    private float _waitTimer;
    private float _attackTimer;
    private float _ambientSoundTimer;
    private float _idleTimer;
    private float _chaseUpdateTimer;

    /// <summary>
    /// Gets the current state of the monster state machine.
    /// </summary>
    public MonsterState CurrentState => _currentState;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            _player = playerObject.transform;
            _playerHealth = playerObject.GetComponent<PlayerHealth>();
        }
        else
        {
            Debug.LogWarning($"{nameof(MonsterAI)} on {name} could not find a GameObject tagged 'Player'.", this);
        }

        _ambientSoundTimer = ambientSoundInterval;
        SetState(MonsterState.Idle);

        if (MazeGenerator.Instance != null)
        {
            MazeGenerator.Instance.OnMazeGenerated += ResetMonster;
        }
    }

    private void OnDestroy()
    {
        if (MazeGenerator.Instance != null)
        {
            MazeGenerator.Instance.OnMazeGenerated -= ResetMonster;
        }
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
        {
            PauseAgentMovement();
            return;
        }

        if (_player == null)
        {
            return;
        }

        switch (_currentState)
        {
            case MonsterState.Idle:
                UpdateIdle();
                break;
            case MonsterState.Patrolling:
                UpdatePatrolling();
                break;
            case MonsterState.Chasing:
                UpdateChasing();
                break;
            case MonsterState.Attacking:
                UpdateAttacking();
                break;
        }
    }

    /// <summary>
    /// Checks whether the monster can see the player within range, FOV cone, and unobstructed line of sight.
    /// </summary>
    /// <returns>True if the player is visible to the monster; otherwise false.</returns>
    public bool CanSeePlayer()
    {
        if (_player == null)
        {
            return false;
        }

        Vector3 directionToPlayer = _player.position - transform.position;
        float distanceToPlayer = directionToPlayer.magnitude;

        if (distanceToPlayer > detectionRange)
        {
            return false;
        }

        if (distanceToPlayer > Mathf.Epsilon)
        {
            float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer.normalized);
            if (angleToPlayer > detectionAngle * 0.5f)
            {
                return false;
            }
        }

        Vector3 rayOrigin = transform.position + Vector3.up * EyeHeightOffset;
        Vector3 rayTarget = _player.position + Vector3.up * TargetHeightOffset;
        Vector3 rayDirection = rayTarget - rayOrigin;
        float rayDistance = rayDirection.magnitude;

        if (rayDistance <= Mathf.Epsilon)
        {
            return true;
        }

        // Line of sight is clear only if no obstacle in obstacleMask blocks the ray.
        return !Physics.Raycast(rayOrigin, rayDirection.normalized, rayDistance, obstacleMask);
    }

    /// <summary>
    /// Checks whether the player is within the monster's omnidirectional hearing radius.
    /// </summary>
    /// <returns>True if the player is within hearing range; otherwise false.</returns>
    public bool CanHearPlayer()
    {
        if (_player == null)
        {
            return false;
        }

        return Vector3.Distance(transform.position, _player.position) <= hearingRange;
    }

    /// <summary>
    /// Transitions the monster to a new state and handles state-entry setup and audio.
    /// </summary>
    /// <param name="newState">The target state to enter.</param>
    public void SetState(MonsterState newState)
    {
        _currentState = newState;

        switch (_currentState)
        {
            case MonsterState.Idle:
                _idleTimer = 0f;
                PauseAgentMovement();
                StopLoopingAudio();
                break;

            case MonsterState.Patrolling:
                ResumeAgentMovement(patrolSpeed);
                _waitTimer = 0f;
                _ambientSoundTimer = ambientSoundInterval;
                StopLoopingAudio();
                SetRandomPatrolDestination();
                break;

            case MonsterState.Chasing:
                ResumeAgentMovement(chaseSpeed);
                _chaseUpdateTimer = 0f;
                PlayChaseAudio();
                break;

            case MonsterState.Attacking:
                PauseAgentMovement();
                _attackTimer = 0f;
                StopLoopingAudio();
                break;
        }
    }

    /// <summary>
    /// Teleports the monster to a new random open position in the maze, clears its path, and resets to Idle.
    /// </summary>
    public void ResetMonster()
    {
        if (MazeGenerator.Instance != null)
        {
            Vector3 spawnPosition = MazeGenerator.Instance.GetRandomOpenPosition();
            if (_agent != null && _agent.enabled)
            {
                _agent.Warp(spawnPosition);
            }
            else
            {
                transform.position = spawnPosition;
            }
        }

        if (_agent != null && _agent.isOnNavMesh)
        {
            _agent.ResetPath();
        }

        _waitTimer = 0f;
        _attackTimer = 0f;
        _idleTimer = 0f;
        _chaseUpdateTimer = 0f;
        _ambientSoundTimer = ambientSoundInterval;

        if (_audioSource != null && _audioSource.isPlaying)
        {
            _audioSource.Stop();
        }

        SetState(MonsterState.Idle);
    }

    private void UpdateIdle()
    {
        if (CanSeePlayer() || CanHearPlayer())
        {
            SetState(MonsterState.Chasing);
            return;
        }

        _idleTimer += Time.deltaTime;
        if (_idleTimer >= IdleTransitionDelay)
        {
            SetState(MonsterState.Patrolling);
        }
    }

    private void UpdatePatrolling()
    {
        ResumeAgentMovement(patrolSpeed);

        if (CanSeePlayer() || CanHearPlayer())
        {
            SetState(MonsterState.Chasing);
            return;
        }

        UpdateAmbientAudio();

        if (_agent != null && _agent.isOnNavMesh && !_agent.pathPending)
        {
            if (!_agent.hasPath || _agent.remainingDistance < PatrolArrivalThreshold)
            {
                _waitTimer += Time.deltaTime;
                if (_waitTimer >= patrolWaitTime)
                {
                    _waitTimer = 0f;
                    SetRandomPatrolDestination();
                }
            }
        }
    }

    private void UpdateChasing()
    {
        ResumeAgentMovement(chaseSpeed);
        PlayChaseAudio();

        _chaseUpdateTimer -= Time.deltaTime;
        if (_chaseUpdateTimer <= 0f)
        {
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.SetDestination(_player.position);
            }
            _chaseUpdateTimer = ChaseDestinationUpdateInterval;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, _player.position);
        if (distanceToPlayer < attackRange)
        {
            SetState(MonsterState.Attacking);
        }
        else if (distanceToPlayer > losePlayerRange)
        {
            SetState(MonsterState.Patrolling);
        }
    }

    private void UpdateAttacking()
    {
        PauseAgentMovement();
        FacePlayer();

        float distanceToPlayer = Vector3.Distance(transform.position, _player.position);
        if (distanceToPlayer > attackRange)
        {
            SetState(MonsterState.Chasing);
            return;
        }

        _attackTimer -= Time.deltaTime;
        if (_attackTimer <= 0f)
        {
            if (_playerHealth != null)
            {
                _playerHealth.TakeDamage(attackDamage);
            }

            if (attackSound != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(attackSound);
            }

            _attackTimer = attackCooldown;
        }
    }

    private void SetRandomPatrolDestination()
    {
        if (MazeGenerator.Instance == null || _agent == null || !_agent.isOnNavMesh)
        {
            return;
        }

        Vector3 destination = MazeGenerator.Instance.GetRandomOpenPosition();
        _agent.SetDestination(destination);
    }

    private void UpdateAmbientAudio()
    {
        if (ambientSounds == null || ambientSounds.Length == 0 || _audioSource == null)
        {
            return;
        }

        _ambientSoundTimer -= Time.deltaTime;
        if (_ambientSoundTimer <= 0f)
        {
            AudioClip clip = ambientSounds[Random.Range(0, ambientSounds.Length)];
            if (clip != null)
            {
                _audioSource.PlayOneShot(clip);
            }

            _ambientSoundTimer = ambientSoundInterval;
        }
    }

    private void PlayChaseAudio()
    {
        if (chaseSound == null || _audioSource == null)
        {
            return;
        }

        if (!_audioSource.isPlaying || _audioSource.clip != chaseSound)
        {
            _audioSource.clip = chaseSound;
            _audioSource.loop = true;
            _audioSource.Play();
        }
    }

    private void StopLoopingAudio()
    {
        if (_audioSource != null && _audioSource.loop && _audioSource.isPlaying)
        {
            _audioSource.Stop();
            _audioSource.loop = false;
            _audioSource.clip = null;
        }
    }

    private void PauseAgentMovement()
    {
        if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = true;
        }
    }

    private void ResumeAgentMovement(float targetSpeed)
    {
        if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = false;
            _agent.speed = targetSpeed;
        }
    }

    private void FacePlayer()
    {
        if (_player == null)
        {
            return;
        }

        Vector3 lookTarget = new Vector3(_player.position.x, transform.position.y, _player.position.z);
        transform.LookAt(lookTarget);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, hearingRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, losePlayerRange);

        Vector3 leftBoundary = Quaternion.Euler(0f, -detectionAngle * 0.5f, 0f) * transform.forward * detectionRange;
        Vector3 rightBoundary = Quaternion.Euler(0f, detectionAngle * 0.5f, 0f) * transform.forward * detectionRange;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + leftBoundary);
        Gizmos.DrawLine(transform.position, transform.position + rightBoundary);
    }
}
