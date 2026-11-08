using UnityEngine;

public sealed class CollectibleNote : MonoBehaviour
{
    private RedLightGameManager _game;
    private Vector3 _startPosition;
    private Transform _noteGlyph;
    private float _phase;
    private bool _collected;

    private void Awake()
    {
        _startPosition = transform.position;
        _noteGlyph = transform.Find("Golden note glyph");
    }

    public void Initialize(RedLightGameManager game, Material gold, int index)
    {
        _game = game;
        _startPosition = transform.position;
        _phase = index * 0.43f;
        var trigger = GetComponent<SphereCollider>();
        if (trigger == null)
            trigger = gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.72f;
        if (_noteGlyph == null)
            BuildGlyph(gold);
    }

    public void Bind(RedLightGameManager game, int index)
    {
        _game = game;
        _phase = index * 0.43f;
        _startPosition = transform.position;
        if (_noteGlyph == null)
            _noteGlyph = transform.Find("Golden note glyph");
    }

    private void BuildGlyph(Material gold)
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
    }

    private void Update()
    {
        if (_collected)
            return;
        transform.position = _startPosition + Vector3.up * (0.82f + Mathf.Sin(Time.time * 2.1f + _phase) * 0.17f);
        if (_noteGlyph != null)
            _noteGlyph.Rotate(Vector3.up, 62f * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected || _game == null || other.GetComponentInParent<RunnerController>() == null)
            return;
        _collected = true;
        gameObject.SetActive(false);
        _game.CollectNote();
    }

    public void ResetNote()
    {
        _collected = false;
        transform.position = _startPosition + Vector3.up * 0.82f;
        gameObject.SetActive(true);
    }
}
