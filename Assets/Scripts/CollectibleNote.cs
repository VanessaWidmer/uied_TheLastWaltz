using UnityEngine;

public sealed class CollectibleNote : MonoBehaviour
{
    private const string ModelResourcePath = "MusicNotes/Nota2";
    private const float ModelHeight = 1.42f;
    private const float RelocationMinSeconds = 5f;
    private const float RelocationMaxSeconds = 10f;
    private const float HiddenSeconds = 0.32f;

    private RedLightGameManager _game;
    private Vector3 _startPosition;
    private Transform _noteGlyph;
    private Renderer[] _renderers;
    private SphereCollider _trigger;
    private float _phase;
    private float _nextRelocationAt;
    private float _reappearAt;
    private bool _collected;
    private bool _relocating;

    public bool IsAvailable => !_collected && isActiveAndEnabled;

    private void Awake()
    {
        _startPosition = transform.position;
        _noteGlyph = FindNoteVisual();
    }

    public void Initialize(RedLightGameManager game, Material gold, int index)
    {
        _game = game;
        _startPosition = transform.position;
        _phase = index * 0.43f + Random.Range(0f, 6.28f);
        ConfigureTrigger();
        EnsureVisual(gold);
        ScheduleRelocation();
    }

    public void Bind(RedLightGameManager game, int index)
    {
        _game = game;
        _phase = index * 0.43f + Random.Range(0f, 6.28f);
        _startPosition = transform.position;
        ConfigureTrigger();
        EnsureVisual(GameWorldBuilder.Material(new Color(1f, 0.67f, 0.16f), true));
        ScheduleRelocation();
    }

    private void ConfigureTrigger()
    {
        _trigger = GetComponent<SphereCollider>();
        if (_trigger == null)
            _trigger = gameObject.AddComponent<SphereCollider>();
        _trigger.isTrigger = true;
        _trigger.radius = 0.82f;
    }

    private Transform FindNoteVisual()
    {
        var imported = transform.Find("Imported music note");
        return imported != null ? imported : transform.Find("Golden note glyph");
    }

    private void EnsureVisual(Material gold)
    {
        var imported = transform.Find("Imported music note");
        if (imported == null)
        {
            var previous = transform.Find("Golden note glyph");
            if (previous != null)
            {
                if (Application.isPlaying)
                    Destroy(previous.gameObject);
                else
                    DestroyImmediate(previous.gameObject);
            }

            var modelAsset = Resources.Load<GameObject>(ModelResourcePath);
            if (modelAsset != null)
            {
                var model = Instantiate(modelAsset, transform, false);
                model.name = "Imported music note";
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
                _noteGlyph = model.transform;
            }
            else
            {
                BuildProceduralGlyph(gold);
            }
        }
        else
        {
            _noteGlyph = imported;
        }

        if (_noteGlyph == null)
            return;

        _renderers = _noteGlyph.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in _renderers)
        {
            if (renderer != null)
                renderer.sharedMaterial = gold;
        }
    }

    private void BuildProceduralGlyph(Material gold)
    {
        _noteGlyph = new GameObject("Golden note glyph").transform;
        _noteGlyph.SetParent(transform, false);
        var brightGold = GameWorldBuilder.Material(new Color(1f, 0.85f, 0.42f), true);
        var head = GameWorldBuilder.Primitive("Note head", PrimitiveType.Sphere, _noteGlyph,
            new Vector3(-0.12f, 0.13f, 0f), new Vector3(0.43f, 0.3f, 0.16f), gold, false);
        head.transform.localRotation = Quaternion.Euler(0f, 0f, -23f);
        GameWorldBuilder.Primitive("Note stem", PrimitiveType.Cylinder, _noteGlyph,
            new Vector3(0.17f, 0.57f, 0f), new Vector3(0.065f, 0.51f, 0.065f), brightGold, false);
        var flag = GameWorldBuilder.Primitive("Note flag", PrimitiveType.Capsule, _noteGlyph,
            new Vector3(0.36f, 0.96f, 0f), new Vector3(0.12f, 0.28f, 0.12f), gold, false);
        flag.transform.localRotation = Quaternion.Euler(0f, 0f, -42f);
        var tip = GameWorldBuilder.Primitive("Note flag tip", PrimitiveType.Sphere, _noteGlyph,
            new Vector3(0.52f, 1.08f, 0f), new Vector3(0.22f, 0.14f, 0.13f), gold, false);
        tip.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
        _renderers = _noteGlyph.GetComponentsInChildren<Renderer>(true);
    }

    private void ScheduleRelocation()
    {
        _relocating = false;
        _nextRelocationAt = Time.time + Random.Range(RelocationMinSeconds, RelocationMaxSeconds);
    }

    private void SetVisible(bool visible)
    {
        if (_renderers != null)
        {
            foreach (var renderer in _renderers)
            {
                if (renderer != null)
                    renderer.enabled = visible;
            }
        }

        if (_trigger != null)
            _trigger.enabled = visible && !_collected;
    }

    private void Update()
    {
        if (_collected)
            return;

        if (_relocating)
        {
            if (Time.time < _reappearAt)
                return;

            _startPosition = _game != null
                ? _game.GetRandomNoteSpawnPosition(this)
                : _startPosition;
            transform.position = _startPosition + Vector3.up * 0.82f;
            _phase = Random.Range(0f, 6.28f);
            _relocating = false;
            SetVisible(true);
            ScheduleRelocation();
        }
        else if (Time.time >= _nextRelocationAt)
        {
            _relocating = true;
            _reappearAt = Time.time + HiddenSeconds;
            SetVisible(false);
            return;
        }

        transform.position = _startPosition + Vector3.up * (0.82f + Mathf.Sin(Time.time * 2.1f + _phase) * 0.17f);
        if (_noteGlyph != null)
            _noteGlyph.Rotate(Vector3.up, 62f * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected || _game == null || other.GetComponentInParent<RunnerController>() == null)
            return;

        _collected = true;
        SetVisible(false);
        _game.CollectNote();
    }

    public void ResetNote()
    {
        _collected = false;
        _startPosition = _game != null
            ? _game.GetRandomNoteSpawnPosition(this)
            : _startPosition;
        transform.position = _startPosition + Vector3.up * 0.82f;
        _phase = Random.Range(0f, 6.28f);
        SetVisible(true);
        ScheduleRelocation();
    }
}
