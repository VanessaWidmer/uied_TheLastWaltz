using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class RunnerController : MonoBehaviour
{
    private CharacterController _character;
    private Transform _visual;
    private Renderer[] _renderers;
    private Vector3 _previousPosition;
    private float _lastMovedAt = -100f;
    private float _stunUntil;
    private float _flashUntil;
    private bool _crouching;
    private Material _runnerMaterial;

    public bool IsCrouching => _crouching;
    public float HorizontalSpeed { get; private set; }
    public Vector3 Position => transform.position;

    public void SetFirstPersonVisibility(bool visible)
    {
        if (_visual == null)
            return;
        if (_renderers == null || _renderers.Length == 0)
            _renderers = _visual.GetComponentsInChildren<Renderer>(true);

        foreach (var renderer in _renderers)
        {
            if (renderer != null)
                renderer.enabled = visible;
        }
    }

    private void Awake()
    {
        BindExisting();
    }

    public void Initialize(Material runnerMaterial)
    {
        _character = GetComponent<CharacterController>();
        _character.radius = 0.38f;
        _character.height = 1.85f;
        _character.center = new Vector3(0f, 0.925f, 0f);
        _character.skinWidth = 0.06f;
        _character.stepOffset = 0.25f;
        _character.minMoveDistance = 0f;

        _visual = transform.Find("Runner model");
        if (_visual == null)
        {
            _visual = new GameObject("Runner model").transform;
            _visual.SetParent(transform, false);
            BuildModel();
        }
        var jacket = _visual.Find("Jacket");
        if (jacket != null)
        {
            var jacketRenderer = jacket.GetComponent<Renderer>();
            jacketRenderer.sharedMaterial = runnerMaterial;
            _runnerMaterial = runnerMaterial;
        }
        _renderers = _visual.GetComponentsInChildren<Renderer>();
        _previousPosition = transform.position;
    }

    public void BindExisting()
    {
        _character = GetComponent<CharacterController>();
        if (_character == null)
            return;

        _visual = transform.Find("Runner model");
        if (_visual == null)
            return;

        var jacket = _visual.Find("Jacket");
        var jacketRenderer = jacket != null ? jacket.GetComponent<Renderer>() : null;
        if (jacketRenderer != null)
            _runnerMaterial = jacketRenderer.material;
        _renderers = _visual.GetComponentsInChildren<Renderer>();
        _previousPosition = transform.position;
    }

    private void BuildModel()
    {
        GameWorldBuilder.Primitive("Jacket", PrimitiveType.Capsule, _visual,
            new Vector3(0f, 0.98f, 0f), new Vector3(0.72f, 0.58f, 0.54f), _runnerMaterial, false);
        GameWorldBuilder.Primitive("Head", PrimitiveType.Sphere, _visual,
            new Vector3(0f, 1.63f, 0.04f), new Vector3(0.56f, 0.59f, 0.55f), GameWorldBuilder.Material(new Color(0.9f, 0.66f, 0.48f)), false);
        GameWorldBuilder.Primitive("Hair", PrimitiveType.Sphere, _visual,
            new Vector3(0f, 1.86f, -0.06f), new Vector3(0.59f, 0.32f, 0.57f), GameWorldBuilder.Material(new Color(0.17f, 0.13f, 0.16f)), false);

        var legMaterial = GameWorldBuilder.Material(new Color(0.13f, 0.22f, 0.28f));
        GameWorldBuilder.Primitive("Left leg", PrimitiveType.Capsule, _visual,
            new Vector3(-0.2f, 0.35f, 0f), new Vector3(0.23f, 0.39f, 0.24f), legMaterial, false);
        GameWorldBuilder.Primitive("Right leg", PrimitiveType.Capsule, _visual,
            new Vector3(0.2f, 0.35f, 0f), new Vector3(0.23f, 0.39f, 0.24f), legMaterial, false);
        var armMaterial = GameWorldBuilder.Material(new Color(0.87f, 0.35f, 0.27f));
        GameWorldBuilder.Primitive("Left arm", PrimitiveType.Capsule, _visual,
            new Vector3(-0.46f, 1.08f, 0f), new Vector3(0.2f, 0.43f, 0.2f), armMaterial, false).transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
        GameWorldBuilder.Primitive("Right arm", PrimitiveType.Capsule, _visual,
            new Vector3(0.46f, 1.08f, 0f), new Vector3(0.2f, 0.43f, 0.2f), armMaterial, false).transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
    }

    private void Update()
    {
        if (_character == null)
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        SetCrouching(keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed || keyboard.cKey.isPressed);

        var input = Vector2.zero;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;

        if (Time.time >= _stunUntil && input.sqrMagnitude > 0f)
        {
            var direction = (transform.right * input.x + transform.forward * input.y).normalized;
            var sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            var speed = sprint ? 8.4f : 5.8f;
            _character.Move(direction * speed * Time.deltaTime);


        }

        var p = transform.position;
        p.x = Mathf.Clamp(p.x, -9.25f, 9.25f);
        p.z = Mathf.Clamp(p.z, 0.65f, 51.8f);
        transform.position = p;

        HorizontalSpeed = new Vector2(p.x - _previousPosition.x, p.z - _previousPosition.z).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        if (HorizontalSpeed > 0.08f)
            _lastMovedAt = Time.time;
        _previousPosition = p;

        if (Time.time > _flashUntil && _runnerMaterial != null)
            _runnerMaterial.color = new Color(0.88f, 0.29f, 0.22f);
    }

    private void SetCrouching(bool crouching)
    {
        if (_crouching == crouching || _character == null)
            return;

        _crouching = crouching;
        _character.height = crouching ? 1.16f : 1.85f;
        _character.center = new Vector3(0f, _character.height * 0.5f, 0f);
        if (_visual != null)
        {
            _visual.localScale = new Vector3(1f, crouching ? 0.66f : 1f, 1f);
            _visual.localPosition = new Vector3(0f, crouching ? -0.22f : 0f, 0f);
        }
    }

    public bool HasMovedRecently(float seconds) => Time.time - _lastMovedAt <= seconds;

    public void ApplyPenalty(float stunDuration)
    {
        _stunUntil = Time.time + stunDuration;
        _flashUntil = Time.time + 0.28f;
        if (_runnerMaterial != null)
            _runnerMaterial.color = new Color(1f, 0.06f, 0.08f);
    }

    public void ResetRunner()
    {
        transform.position = new Vector3(0f, 0.04f, 1.4f);
        transform.rotation = Quaternion.identity;
        _previousPosition = transform.position;
        _lastMovedAt = -100f;
        _stunUntil = 0f;
        _flashUntil = 0f;
        HorizontalSpeed = 0f;
        SetCrouching(false);
    }

    public Vector3[] GetVisionSamplePoints()
    {
        var mid = _crouching ? 0.73f : 1.08f;
        var top = _crouching ? 1.02f : 1.55f;
        var side = transform.right * 0.25f;
        return new[]
        {
            transform.position + Vector3.up * mid,
            transform.position + Vector3.up * mid + side,
            transform.position + Vector3.up * mid - side,
            transform.position + Vector3.up * top
        };
    }
}
