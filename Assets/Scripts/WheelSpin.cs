using System.Collections.Generic;
using UnityEngine;

/// <summary>Rolls a car model's wheels (child objects named <c>Wheel_*</c>, pivot at the hub) by how far
/// the car has moved. Works for the player and the rival alike; a model without such parts is left alone.</summary>
public class WheelSpin : MonoBehaviour
{
    private readonly List<Transform> wheels = new List<Transform>();
    private readonly List<float> radii = new List<float>();
    private Vector3 lastPosition;

    /// <summary>Call after the model has its final scale, so wheel radii are measured in world units.</summary>
    public void Bind(GameObject model)
    {
        wheels.Clear();
        radii.Clear();
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            var r = t.name.StartsWith("Wheel_") ? t.GetComponent<Renderer>() : null;
            if (r == null) continue;
            wheels.Add(t);
            radii.Add(r.bounds.extents.y);
        }
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        float distance = Vector3.Dot(transform.position - lastPosition, transform.forward);
        lastPosition = transform.position;
        Roll(distance);
    }

    public void Roll(float distance)
    {
        for (int i = 0; i < wheels.Count; i++)
        {
            // A replaced model is destroyed at the end of the frame.
            if (wheels[i] != null)
                wheels[i].Rotate(transform.right, WheelMath.RollDegrees(distance, radii[i]), Space.World);
        }
    }
}
