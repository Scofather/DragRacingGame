using UnityEngine;

public class AIOpponent : MonoBehaviour
{
    public CarPhysics car;
    public RaceTimer  raceTimer;

    [Header("Difficulty")]
    public float reactionDelay  = 0.35f;
    public float speedBias      = 0.97f;  // <1 = easier, >1 = harder
    public float randomVariance = 0.05f;  // random speed nudge each race
    [Range(0f, 1f)]
    [Tooltip("Driving skill: 0 over-revs the launch, shifts early and floors it through wheelspin; 1 drives near-perfectly.")]
    public float skill = 0.6f;

    [Header("Finish")]
    public float finishZ          = 402.33f;
    public float stopDeceleration = 40f;

    public bool  HasFinished => hasFinished;
    public float FinishTime  => finishTime;

    private bool  staged;
    private bool  raceStarted;
    private bool  launched;
    private bool  hasFinished;
    private float reactionTimer;
    private float elapsed;
    private float finishTime;
    private float shiftRPM;
    private float spinThrottle;

    private bool  baseCaptured;
    private float baseMaxVelocity;
    private float baseMaxTorque;

    private void Start()
    {
        if (!baseCaptured) Configure(speedBias, reactionDelay, skill);
    }

    public void Configure(float bias, float reaction, float driverSkill)
    {
        if (car == null) return;
        if (!baseCaptured)
        {
            baseCaptured    = true;
            baseMaxVelocity = car.maxVelocity;
            baseMaxTorque   = car.maxTorque;
        }

        speedBias = bias;
        skill     = Mathf.Clamp01(driverSkill);
        float b = Mathf.Clamp(bias + Random.Range(-randomVariance, randomVariance), 0.7f, 1.2f);
        car.maxVelocity = baseMaxVelocity * b;
        car.maxTorque   = baseMaxTorque   * b;
        reactionDelay   = Mathf.Max(0.05f, reaction + Random.Range(-0.08f, 0.08f));

        // The rival shifts by hand: a skilled one near the limiter, a poor one early.
        car.isManual = true;
        shiftRPM     = car.maxRPM * Mathf.Lerp(0.8f, 0.96f, skill) + Random.Range(-150f, 150f);
        // A poor driver keeps the throttle pinned through wheelspin; a good one feathers it.
        spinThrottle = Mathf.Lerp(1f, 0.6f, skill);
    }

    /// <summary>Rolls into the beams and builds revs. Called by GameManager when the countdown starts;
    /// call after the weather is set, since the launch RPM is picked for the grip.</summary>
    public void Stage()
    {
        if (car == null) return;
        staged = true;
        float ideal = car.IdealLaunchRPM();
        // Skill decides how close to the right launch RPM it gets; misses are on the high side.
        float miss = (1f - skill) * Random.Range(800f, 2500f);
        car.launchRPM = Mathf.Clamp(ideal + miss, 1500f, car.maxRPM - 500f);
        car.LineLock = true;
    }

    /// <summary>Stops revving on the line, e.g. after the player's red light.</summary>
    public void Unstage()
    {
        staged = false;
    }

    private void Update()
    {
        if (raceTimer == null || car == null) return;

        if (!raceStarted)
        {
            if (car.LineLock) car.ApplyThrottle(staged ? 1f : 0f); // revs against the two-step
            if (raceTimer.IsRacing)
            {
                raceStarted   = true;
                reactionTimer = reactionDelay;
                elapsed       = raceTimer.FinalTime;
            }
            return;
        }

        if (hasFinished)
        {
            car.ApplyThrottle(0f);
            car.velocity = Mathf.Max(0f, car.velocity - stopDeceleration * Time.deltaTime);
            return;
        }

        // Own clock: the race timer stops when the player finishes, the rival may still be running.
        elapsed += Time.deltaTime;

        if (!launched)
        {
            reactionTimer -= Time.deltaTime;
            if (reactionTimer <= 0f)
            {
                launched     = true;
                car.LineLock = false; // dump the clutch
            }
        }

        if (launched && !car.IsShifting && car.WheelRPM >= shiftRPM) car.ShiftUp();
        car.ApplyThrottle(car.IsSpinning ? spinThrottle : 1f);

        if (transform.position.z >= finishZ)
        {
            hasFinished = true;
            finishTime  = elapsed;
        }
    }
}
