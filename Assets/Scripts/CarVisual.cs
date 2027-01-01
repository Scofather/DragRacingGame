using UnityEngine;

/// <summary>Shows a car's model in place of the scene builder's primitive shapes. The model is a prefab
/// at <c>Resources/&lt;CarSpec.ModelPath&gt;</c> (e.g. Assets/ThirdParty/Resources/Cars/kestrel_r.prefab),
/// scaled to the car's 4.5 m length. With no prefab there the primitive car stays: never an error.</summary>
public class CarVisual : MonoBehaviour
{
    private const float CarLength = 4.5f;
    private GameObject model;
    private string shownPath;

    public void Show(CarSpec car)
    {
        if (car == null || car.ModelPath == shownPath) return;
        shownPath = car.ModelPath;
        if (model != null) Destroy(model);
        model = null;

        var prefab = Resources.Load<GameObject>(car.ModelPath);
        SetPrimitivesVisible(prefab == null);
        if (prefab == null) return;

        model = Instantiate(prefab, transform);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        Bounds b = RendererBounds(model);
        if (b.size.z > 0.01f) model.transform.localScale *= CarLength / b.size.z;

        var spin = GetComponent<WheelSpin>();
        if (spin == null) spin = gameObject.AddComponent<WheelSpin>();
        spin.Bind(model);
    }

    // The builder's body parts are this car's direct children with a MeshRenderer (not the camera, not
    // smoke or flame particles).
    private void SetPrimitivesVisible(bool visible)
    {
        foreach (Transform child in transform)
        {
            if (child.name == "Model") continue;
            // Includes nested parts: each builder wheel carries its rim as a child.
            foreach (var r in child.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = visible;
        }
    }

    private static Bounds RendererBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds();
        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
