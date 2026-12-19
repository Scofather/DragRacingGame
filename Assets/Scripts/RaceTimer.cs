using UnityEngine;
using UnityEngine.UI;

// Runs after the cars have moved for the frame, so a crossing is seen in the frame it happens.
[DefaultExecutionOrder(100)]
public class RaceTimer : MonoBehaviour
{
    public Text timerText;
    [Tooltip("The player's car. Only this car stops the clock (GameManager fills it in when empty).")]
    public CarPhysics playerCar;

    private float startTime;
    private float raceTime = 0f;
    private bool isRacing = false;
    private bool isFinished = false;

    public bool IsFinished => isFinished;
    public bool IsRacing   => isRacing;
    public float FinalTime  => raceTime;

    /// <summary>The finish line: this object's z. Both cars finish when their centre reaches it.</summary>
    public float FinishZ => transform.position.z;

    public void StartRace()
    {
        if (isFinished || isRacing) return;
        isRacing  = true;
        startTime = Time.time;
    }

    /// <summary>Race time at which a car now at <paramref name="z"/>, moving at <paramref name="velocity"/> m/s,
    /// crossed the finish line. Exact to within the frame, so a photo finish doesn't depend on frame timing.</summary>
    public float CrossingTime(float z, float velocity)
    {
        float overshoot = velocity > 0f ? (z - FinishZ) / velocity : 0f;
        return Time.time - startTime - Mathf.Max(0f, overshoot);
    }

    private void Update()
    {
        if (isFinished || !isRacing) return;

        if (playerCar != null && playerCar.transform.position.z >= FinishZ)
        {
            raceTime   = CrossingTime(playerCar.transform.position.z, playerCar.velocity);
            isRacing   = false;
            isFinished = true;
            if (timerText != null) timerText.color = Color.green;
        }
        else
        {
            raceTime = Time.time - startTime;
        }

        if (timerText != null)
            timerText.text = string.Format("Time: {0:F2}s", raceTime);
    }
}
