using UnityEngine;

/// <summary>Single reusable bonus-time pickup. The manager spawns it every 20-30 seconds.</summary>
public sealed class ClockPickup : MonoBehaviour
{
    // Model must be at Assets/Resources/Clock/WallClock_LP.fbx (path has no file extension).
    // Optional material: Assets/Resources/Clock/ClockMaterial.mat (used automatically if present).
    private const string ModelResourcePath = "Clock/WallClock_LP";
    private const string MaterialResourcePath = "Clock/ClockMaterial";
    private const float ModelHeight = 1.5f;
    private const float LifetimeSeconds = 12f;   // how long it stays before vanishing
    private const bool OverrideMaterial = false; // true = always replace the model's materials

    private RedLightGameManager _game;
    private Transform _visual;
    private Renderer[] _renderers;
    private SphereCollider _trigger;
    private Vector3 _basePosition;
    private float _phase;
    private float _expiresAt;
    private bool _active;

    public bool IsActive => _active;

    public void Initialize(RedLightGameManager game)
    {
        _game = game;

        _trigger = gameObject.AddComponent<SphereCollider>();
        _trigger.isTrigger = true;
        _trigger.radius = 0.95f;

        var material = Resources.Load<Material>(MaterialResourcePath);
        var hasCustomMaterial = material != null;
        if (material == null)
            material = GameWorldBuilder.Material(new Color(0.35f, 0.85f, 1f), true); // placeholder only
        var modelAsset = Resources.Load<GameObject>(ModelResourcePath);
        if (modelAsset != null)
        {
            var model = Instantiate(modelAsset, transform, false);
            model.name = "Imported clock";
            var modelRenderers = model.GetComponentsInChildren<Renderer>(true);
            if (modelRenderers.Length > 0)
            {
                var bounds = modelRenderers[0].bounds;
                for (var i = 1; i < modelRenderers.Length; i++)
                    bounds.Encapsulate(modelRenderers[i].bounds);

                var scale = ModelHeight / Mathf.Max(0.01f, bounds.size.y);
                var localCenter = model.transform.InverseTransformPoint(bounds.center);
                model.transform.localScale = Vector3.one * scale;
                model.transform.localPosition = -localCenter * scale;
            }
            _visual = model.transform;
        }
        else
        {
            Debug.LogWarning("Clock model not found at Assets/Resources/" + ModelResourcePath + ". Using a placeholder.");
            var placeholder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(placeholder.GetComponent<Collider>());
            placeholder.name = "Placeholder clock";
            placeholder.transform.SetParent(transform, false);
            placeholder.transform.localScale = new Vector3(1f, 0.12f, 1f);
            placeholder.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _visual = placeholder.transform;
        }

        _renderers = _visual.GetComponentsInChildren<Renderer>(true);
        if (hasCustomMaterial || OverrideMaterial || modelAsset == null)
        {
            foreach (var r in _renderers)
            {
                // The FBX may have several material slots (rim, face...). Fill all of them.
                var slots = r.sharedMaterials;
                for (var i = 0; i < slots.Length; i++)
                    slots[i] = material;
                r.sharedMaterials = slots;
            }
        }

        Hide();
    }

    public void Spawn(Vector3 groundPosition)
    {
        _basePosition = groundPosition;
        _phase = Random.Range(0f, 6.28f);
        _expiresAt = Time.time + LifetimeSeconds;
        transform.position = _basePosition + Vector3.up * 0.9f;
        SetVisible(true);
    }

    public void Hide()
    {
        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        _active = visible;
        if (_renderers != null)
        {
            foreach (var r in _renderers)
            {
                if (r != null)
                    r.enabled = visible;
            }
        }
        if (_trigger != null)
            _trigger.enabled = visible;
    }

    private void Update()
    {
        if (!_active)
            return;

        if (Time.time >= _expiresAt)
        {
            Hide();
            if (_game != null)
                _game.ClockExpired();
            return;
        }

        transform.position = _basePosition + Vector3.up * (0.9f + Mathf.Sin(Time.time * 2.1f + _phase) * 0.17f);
        if (_visual != null)
            _visual.Rotate(Vector3.up, 62f * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_active || _game == null || other.GetComponentInParent<RunnerController>() == null)
            return;

        Hide();
        _game.CollectClock();
    }
}