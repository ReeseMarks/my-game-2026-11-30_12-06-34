using UnityEngine;

/// <summary>
/// Collectible coin behavior supporting idle rotation/bobbing animation, player-proximity
/// magnetism scaled by the "coin_magnet" upgrade, and pickup rewards/effects.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class Coin : MonoBehaviour
{
    private const string PlayerTag = "Player";
    private const string MagnetUpgradeId = "coin_magnet";

    [Header("Animation")]
    [Tooltip("Rotation speed around the Y axis in degrees per second.")]
    [SerializeField] private float rotationSpeed = 90f;

    [Tooltip("Vertical bobbing oscillation speed in radians per second.")]
    [SerializeField] private float bobSpeed = 2f;

    [Tooltip("Vertical bobbing amplitude in world units.")]
    [SerializeField] private float bobHeight = 0.15f;

    [Header("Value")]
    [Tooltip("Currency value awarded when this coin is collected.")]
    [SerializeField] private int coinValue = 1;

    [Tooltip("Amount of flashlight battery restored when this coin is collected.")]
    [SerializeField] private float batteryRestoreAmount = 10f;

    [Header("Magnet")]
    [Tooltip("Base distance in world units at which the coin begins moving toward the player.")]
    [SerializeField] private float baseMagnetRange = 1.5f;

    [Header("Effects")]
    [Tooltip("Optional sound effect played at the coin's position upon pickup.")]
    [SerializeField] private AudioClip pickupSound;

    [Tooltip("Optional particle/VFX prefab spawned upon pickup and destroyed after 2 seconds.")]
    [SerializeField] private GameObject pickupEffectPrefab;

    private float _magnetRange;
    private float _magnetSpeed = 5f;
    private Vector3 _startPosition;
    private Transform _player;
    private bool _collected = false;

    private void Reset()
    {
        SphereCollider sphereCollider = GetComponent<SphereCollider>();
        if (sphereCollider != null)
        {
            sphereCollider.isTrigger = true;
        }
    }

    private void Start()
    {
        _startPosition = transform.position;

        SphereCollider sphereCollider = GetComponent<SphereCollider>();
        if (sphereCollider != null)
        {
            sphereCollider.isTrigger = true;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag(PlayerTag);
        if (playerObject != null)
        {
            _player = playerObject.transform;
        }

        float magnetBonus = UpgradeManager.Instance != null
            ? UpgradeManager.Instance.GetUpgradeValue(MagnetUpgradeId, 0f)
            : 0f;
        _magnetRange = Mathf.Max(0f, baseMagnetRange + magnetBonus);
    }

    private void Update()
    {
        if (_collected)
        {
            return;
        }

        transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f);

        if (_player != null && Vector3.Distance(transform.position, _player.position) < _magnetRange)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                _player.position,
                _magnetSpeed * Time.deltaTime);
            _startPosition = transform.position;
        }
        else
        {
            transform.position = _startPosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(PlayerTag) && !_collected)
        {
            _collected = true;

            RunManager.Instance?.AddCoinToRun(coinValue);
            CurrencyManager.Instance?.AddCoin(coinValue);

            if (batteryRestoreAmount > 0f)
            {
                FlashlightController flashlight = other.GetComponentInChildren<FlashlightController>();
                if (flashlight == null)
                {
                    flashlight = FindObjectOfType<FlashlightController>();
                }
                flashlight?.RestoreBattery(batteryRestoreAmount);
            }

            if (pickupSound != null)
            {
                AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            }

            if (pickupEffectPrefab != null)
            {
                GameObject effectInstance = Instantiate(pickupEffectPrefab, transform.position, Quaternion.identity);
                Destroy(effectInstance, 2f);
            }

            Destroy(gameObject);
        }
    }
}
