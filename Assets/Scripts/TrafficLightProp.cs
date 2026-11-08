using UnityEngine;

public sealed class TrafficLightProp : MonoBehaviour
{
    private Renderer _greenRenderer;
    private Renderer _redRenderer;
    private Light _signalLight;
    private Material _greenOn;
    private Material _greenOff;
    private Material _redOn;
    private Material _redOff;

    private void Awake()
    {
        BindExisting();
    }

    public void Initialize()
    {
        var housing = GameWorldBuilder.Material(new Color(0.055f, 0.075f, 0.08f));
        var steel = GameWorldBuilder.Material(new Color(0.2f, 0.24f, 0.23f));
        _greenOn = GameWorldBuilder.Material(new Color(0.18f, 1f, 0.4f), true);
        _greenOff = GameWorldBuilder.Material(new Color(0.055f, 0.23f, 0.12f));
        _redOn = GameWorldBuilder.Material(new Color(1f, 0.12f, 0.08f), true);
        _redOff = GameWorldBuilder.Material(new Color(0.25f, 0.05f, 0.05f));

        GameWorldBuilder.Primitive("Signal post", PrimitiveType.Cylinder, transform,
            new Vector3(0f, 2.15f, 0f), new Vector3(0.14f, 2.15f, 0.14f), steel, true);
        GameWorldBuilder.Primitive("Signal housing", PrimitiveType.Cube, transform,
            new Vector3(0f, 4.05f, 0f), new Vector3(1.25f, 2.2f, 0.72f), housing, true);
        _redRenderer = GameWorldBuilder.Primitive("Red lens", PrimitiveType.Sphere, transform,
            new Vector3(0f, 4.58f, 0.42f), new Vector3(0.68f, 0.68f, 0.3f), _redOff, false).GetComponent<Renderer>();
        _greenRenderer = GameWorldBuilder.Primitive("Green lens", PrimitiveType.Sphere, transform,
            new Vector3(0f, 3.54f, 0.42f), new Vector3(0.68f, 0.68f, 0.3f), _greenOff, false).GetComponent<Renderer>();
        var lamp = new GameObject("Signal glow").transform;
        lamp.SetParent(transform, false);
        lamp.localPosition = new Vector3(0f, 3.5f, 1.1f);
        _signalLight = lamp.gameObject.AddComponent<Light>();
        _signalLight.type = LightType.Point;
        _signalLight.range = 11f;
        _signalLight.intensity = 0f;
        SetGreen(true);
    }

    public void BindExisting()
    {
        if (_greenOn != null && _greenOff != null && _redOn != null && _redOff != null)
            return;

        var greenLens = transform.Find("Green lens");
        var redLens = transform.Find("Red lens");
        if (greenLens == null || redLens == null)
            return;

        _greenRenderer = greenLens.GetComponent<Renderer>();
        _redRenderer = redLens.GetComponent<Renderer>();
        _greenOn = _greenRenderer.sharedMaterial;
        _redOff = _redRenderer.sharedMaterial;
        _greenOff = new Material(_greenOn);
        _redOn = new Material(_redOff);
        SetMaterialLook(_greenOff, new Color(0.055f, 0.23f, 0.12f), false);
        SetMaterialLook(_redOn, new Color(1f, 0.12f, 0.08f), true);

        var signalGlow = transform.Find("Signal glow");
        if (signalGlow != null)
            _signalLight = signalGlow.GetComponent<Light>();
    }

    private static void SetMaterialLook(Material material, Color color, bool emissive)
    {
        material.color = color;
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.65f);
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", Color.black);
        }
    }

    public void SetGreen(bool green)
    {
        if (_redRenderer == null || _greenRenderer == null)
            return;

        _greenRenderer.sharedMaterial = green ? _greenOn : _greenOff;
        _redRenderer.sharedMaterial = green ? _redOff : _redOn;
        _signalLight.color = green ? new Color(0.15f, 1f, 0.3f) : new Color(1f, 0.1f, 0.07f);
        _signalLight.intensity = 4.5f;
    }
}
