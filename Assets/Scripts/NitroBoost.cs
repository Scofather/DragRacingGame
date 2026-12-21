using UnityEngine;

public class NitroBoost : MonoBehaviour
{
    public CarPhysics car;
    public float boostMultiplier = 1.6f;
    public float drainRate       = 20f;
    public float rechargeRate    = 8f;
    public float startingNitro   = 100f;

    [Tooltip("Set by GameManager: nitro only fires while the race is running, so the countdown can't drain it.")]
    public bool canUse = true;

    public bool  IsActive   => isActive;
    public float NitroLevel => nitroLevel;

    private float nitroLevel;
    private bool  isActive;
    private bool  uiHeld;
    private float baseMaxVelocity;
    private float baseMaxTorque;

    private void Awake()
    {
        nitroLevel = startingNitro;
    }

    private void Start()
    {
        if (car != null)
        {
            baseMaxVelocity = car.maxVelocity;
            baseMaxTorque   = car.maxTorque;
        }
    }

    /// <summary>Sets nitro strength and tank size from upgrades and fills the tank. Call after
    /// CarPhysics.ApplyStats: the boost multiplies the car's upgraded torque and top speed.</summary>
    public void ApplyStats(CarStats s)
    {
        DeactivateNitro();
        boostMultiplier = s.NitroBoost;
        startingNitro   = s.NitroCapacity;
        nitroLevel      = startingNitro;
        if (car != null)
        {
            baseMaxVelocity = car.maxVelocity;
            baseMaxTorque   = car.maxTorque;
        }
    }

    // On-screen NOS button (hold). Works alongside the shift buttons on multi-touch.
    public void OnNitroDown() => uiHeld = true;
    public void OnNitroUp()   => uiHeld = false;

    public void ActivateNitro()
    {
        if (nitroLevel <= 0f || car == null || isActive) return;
        isActive        = true;
        car.maxVelocity = baseMaxVelocity * boostMultiplier;
        car.maxTorque   = baseMaxTorque   * boostMultiplier;
    }

    public void DeactivateNitro()
    {
        if (!isActive) return;
        isActive = false;
        if (car != null)
        {
            car.maxVelocity = baseMaxVelocity;
            car.maxTorque   = baseMaxTorque;
        }
    }

    private void Update()
    {
        // Held state, not key-down edges: an edge missed while clicking a shift button,
        // or pressed before nitro was ready, no longer locks nitro out until N is re-pressed.
        bool wanted = canUse && (uiHeld || Input.GetKey(KeyCode.N));
        if (wanted) ActivateNitro();
        else        DeactivateNitro();

        if (isActive)
        {
            nitroLevel -= drainRate * Time.deltaTime;
            if (nitroLevel <= 0f)
            {
                nitroLevel = 0f;
                DeactivateNitro();
            }
        }
        else if (nitroLevel < startingNitro)
        {
            nitroLevel = Mathf.Min(nitroLevel + rechargeRate * Time.deltaTime, startingNitro);
        }
    }
}
