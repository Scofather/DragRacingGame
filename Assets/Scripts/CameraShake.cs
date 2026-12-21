using UnityEngine;

/// <summary>Short camera kicks for launches and shifts, and a light rumble under nitro. Offsets the
/// camera around its rest position, so it works with the camera parented to the car.</summary>
public class CameraShake : MonoBehaviour
{
    private Vector3 rest;
    private float strength, timeLeft, duration, rumble;

    private void Awake() => rest = transform.localPosition;

    public void Kick(float amount, float seconds)
    {
        if (amount < strength * (timeLeft / Mathf.Max(duration, 0.0001f))) return; // a bigger kick is still running
        strength = amount; duration = timeLeft = seconds;
    }

    /// <summary>Continuous shake while set (0 to stop).</summary>
    public void SetRumble(float amount) => rumble = amount;

    private void LateUpdate()
    {
        float amount = rumble;
        if (timeLeft > 0f)
        {
            timeLeft -= Time.deltaTime;
            amount += strength * Mathf.Max(0f, timeLeft / duration);
        }
        transform.localPosition = rest + (amount > 0f ? Random.insideUnitSphere * amount : Vector3.zero);
    }
}
