using System;
using UnityEngine;

/// <summary>
/// Manages player health, continuous passive health drain during active gameplay,
/// upgrade scaling, damage/healing methods, and death notification.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [Tooltip("Base maximum health before applying max_health upgrades.")]
    [SerializeField] private float baseMaxHealth = 100f;

    [Tooltip("Base health points drained per second while playing before health_drain upgrades.")]
    [SerializeField] private float baseHealthDrainRate = 1f;

    private float _currentHealth;
    private float _maxHealth;
    private float _drainRate;
    private bool _isDead;

    /// <summary>
    /// Gets the player's current health points.
    /// </summary>
    public float CurrentHealth => _currentHealth;

    /// <summary>
    /// Gets the player's effective maximum health points for the current run.
    /// </summary>
    public float MaxHealth => _maxHealth;

    /// <summary>
    /// Gets the normalized health ratio in the range [0, 1].
    /// </summary>
    public float HealthPercent => _maxHealth > 0f ? _currentHealth / _maxHealth : 0f;

    /// <summary>
    /// Invoked whenever health changes, passing (currentHealth, maxHealth).
    /// </summary>
    public event Action<float, float> OnHealthChanged;

    /// <summary>
    /// Invoked once when the player's health reaches zero.
    /// </summary>
    public event Action OnPlayerDied;

    private void Start()
    {
        ResetHealth();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRunStarted += ResetHealth;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRunStarted -= ResetHealth;
        }
    }

    private void Update()
    {
        if (_isDead)
        {
            return;
        }

        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
        {
            return;
        }

        _currentHealth = Mathf.Max(0f, _currentHealth - _drainRate * Time.deltaTime);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

        if (_currentHealth <= 0f)
        {
            Die();
        }
    }

    /// <summary>
    /// Initializes maximum health and drain rate from base values and <see cref="UpgradeManager"/>,
    /// then refills current health to maximum.
    /// </summary>
    public void InitializeHealth()
    {
        float maxHealthBonus = UpgradeManager.Instance != null
            ? UpgradeManager.Instance.GetUpgradeValue("max_health", 0f)
            : 0f;

        float drainReduction = UpgradeManager.Instance != null
            ? UpgradeManager.Instance.GetUpgradeValue("health_drain", 0f)
            : 0f;

        _maxHealth = Mathf.Max(1f, baseMaxHealth + maxHealthBonus);
        _drainRate = Mathf.Max(0.1f, baseHealthDrainRate - drainReduction);
        _currentHealth = _maxHealth;
    }

    /// <summary>
    /// Applies damage to the player, clamping health to zero and triggering death if depleted.
    /// </summary>
    /// <param name="amount">Amount of damage to inflict.</param>
    public void TakeDamage(float amount)
    {
        if (_isDead || amount <= 0f)
        {
            return;
        }

        _currentHealth = Mathf.Max(0f, _currentHealth - amount);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

        if (_currentHealth <= 0f)
        {
            Die();
        }
    }

    /// <summary>
    /// Restores health to the player, clamping to <see cref="MaxHealth"/>.
    /// </summary>
    /// <param name="amount">Amount of health to restore.</param>
    public void Heal(float amount)
    {
        if (_isDead || amount <= 0f)
        {
            return;
        }

        _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    /// <summary>
    /// Resets death state, re-initializes health from current upgrades, and notifies listeners.
    /// </summary>
    public void ResetHealth()
    {
        _isDead = false;
        InitializeHealth();
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    /// <summary>
    /// Handles player death exactly once by raising <see cref="OnPlayerDied"/>
    /// and ending the active run through <see cref="GameManager"/>.
    /// </summary>
    private void Die()
    {
        if (_isDead)
        {
            return;
        }

        _isDead = true;
        OnPlayerDied?.Invoke();
        GameManager.Instance?.EndRun(true);
    }
}
