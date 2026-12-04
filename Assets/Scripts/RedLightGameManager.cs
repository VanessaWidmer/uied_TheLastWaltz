using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class RedLightGameManager : MonoBehaviour
{
    public const float FinishZ = 49f;
    public const int TotalNotes = 30;
    private const int SpawnedNoteCount = 35;
    private const int VisiblePointsToBeSeen = 2; // raise to 2 to allow partial peeking
    private const float SlowdownSeconds = 2f;     // music starts slowing this long before red
    private const float SlowdownMinPitch = 0.4f;  // pitch right before the music stops (1 = normal)
    private const float ClockBonusSeconds = 20f;
    private const float ClockMinInterval = 20f;
    private const float ClockMaxInterval = 30f;

    [SerializeField] public GameObject ballerinaPrefab;
    [SerializeField] public AnimationClip ballerinaSpinPose;

    private enum SignalPhase { Green, Red }

    private RunnerController _runner;
    private CameraFollow _cameraFollow;
    private BallerinaMusicBox _ballerina;
    private GameHud _hud;
    private AudioSource _audio;   // music only (can be paused/resumed)
    private AudioSource _sfx;     // one-shot sound effects
    private AudioClip _greenMusic;
    private AudioClip _greenTone;
    private AudioClip _redTone;
    private AudioClip _hitTone;
    private readonly List<CollectibleNote> _notes = new List<CollectibleNote>();
    private TeddyBearCover[] _teddies = new TeddyBearCover[0];
    private ClockPickup _clock;
    private float _nextClockAt;

    private SignalPhase _phase;
    private float _phaseTime;
    private float _timeRemaining;
    private float _nextVisionCheck;
    private float _nextPenaltyTime;
    private int _health;
    private int _noteCount;
    private bool _playing;
    private bool _musicStarted;
    private bool _atMainMenu;
    private bool _paused;

    private static readonly Color TrackColor = new Color(0.085f, 0.065f, 0.105f);
    private static readonly Color TrackEdgeColor = new Color(0.34f, 0.16f, 0.25f);
    private static readonly Color DarkTeal = new Color(0.025f, 0.035f, 0.055f);
    private static readonly Color NoteGold = new Color(1f, 0.67f, 0.16f);

    private void Awake()
    {
        Application.targetFrameRate = 60;
        Time.timeScale = 0f;
        _atMainMenu = true;
        _notes.Clear();
        var preview = GameObject.Find("Generated Game World");
        if (preview != null)
        {
            // The editor-baked course already has working URP materials. Reuse it at runtime
            // so Play mode does not replace those materials with transient shader instances.
            _runner = preview.GetComponentInChildren<RunnerController>(true);
            _ballerina = preview.GetComponentInChildren<BallerinaMusicBox>(true);
            _notes.AddRange(preview.GetComponentsInChildren<CollectibleNote>(true));

            if (_ballerina != null && ballerinaSpinPose != null)
            {
                var model = _ballerina.transform.Find("Imported ballerina model");
                if (model != null)
                    _ballerina.ApplySpinPose(model.gameObject, ballerinaSpinPose);
            }

            BuildLightingAndCamera();
            if (_runner != null)
            {
                _runner.BindExisting();
                _cameraFollow.Follow(_runner.transform);
            }
            for (var i = 0; i < _notes.Count; i++)
                _notes[i].Bind(this, i);
        }
        else
        {
            GameWorldBuilder.Root = new GameObject("Generated Game World").transform;
            BuildLightingAndCamera();
            BuildCourse();
            BuildRunner();
            BuildBallerina();
            BuildFinishGate();
            BuildNotes();
        }

_teddies = FindObjectsByType<TeddyBearCover>();
EnsureNotePool();
        BuildClock();
        BuildAudio();
        BuildHud();
        ReturnToMainMenu();
    }

    /// <summary>Builds the level as ordinary scene objects so it can be viewed and edited in the Editor.</summary>
    public void BuildEditorPreview()
    {
        _notes.Clear();
        var existing = GameObject.Find("Generated Game World");
        if (existing != null)
            DestroyImmediate(existing);

        GameWorldBuilder.Root = new GameObject("Generated Game World").transform;
        BuildLightingAndCamera();
        BuildCourse();
        BuildRunner();
        BuildBallerina();
        BuildFinishGate();
        BuildNotes();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (_atMainMenu)
            return;

        if (_paused)
        {
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                ResumeGame();
            return;
        }

        if (!_playing)
        {
            if (keyboard != null)
            {
                if (keyboard.rKey.wasPressedThisFrame)
                    RestartRound();
                else if (keyboard.escapeKey.wasPressedThisFrame)
                    ReturnToMainMenu();
            }
            return;
        }

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            PauseGame();
            return;
        }

        _timeRemaining -= Time.deltaTime;
        _phaseTime -= Time.deltaTime;
        if (_timeRemaining <= 0f)
        {
            var message = _noteCount >= TotalNotes
                ? "You gathered 30 notes, but did not reach the finish line in time."
                : "You gathered " + _noteCount + " of " + TotalNotes + " notes. Collect 30 before time expires.";
            EndRound(false, "TIME EXPIRED", message);
            return;
        }

        if (_phaseTime <= 0f)
        {
            if (_phase == SignalPhase.Green)
                EnterRed();
            else
                EnterGreen();
        }

        UpdateMusicSlowdown();

        if (_phase == SignalPhase.Red && Time.time >= _nextVisionCheck)
        {
            _nextVisionCheck = Time.time + 0.085f;
            if (_runner.HasMovedRecently(0.13f) && CanBallerinaSeeRunner())
                ApplyRedLightPenalty();
        }

        if (_clock != null && !_clock.IsActive && Time.time >= _nextClockAt)
            SpawnClock();

        if (_runner.Position.z >= FinishZ)
        {
            if (_noteCount >= TotalNotes)
                EndRound(true, "FINISH LINE", "You made it across with all 30 golden notes.");
            else
                EndRound(false, "NOT ENOUGH NOTES", "You crossed the line with " + _noteCount + " of " + TotalNotes + " notes. Collect 30 before you finish.");
            return;
        }

        _hud.UpdateRound(_timeRemaining, _health, _noteCount, Mathf.Clamp01(_runner.Position.z / FinishZ));
    }

    private void BuildLightingAndCamera()
    {
        RenderSettings.ambientSkyColor = new Color(0.055f, 0.065f, 0.11f);
        RenderSettings.ambientEquatorColor = new Color(0.04f, 0.025f, 0.06f);
        RenderSettings.ambientGroundColor = new Color(0.012f, 0.012f, 0.025f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.018f, 0.012f, 0.03f);
        RenderSettings.fogStartDistance = 14f;
        RenderSettings.fogEndDistance = 78f;

      Light sun = null;
      var existingLights = FindObjectsByType<Light>();
      foreach (var candidate in existingLights)
      {
            if (candidate.type == LightType.Directional)
            {
                sun = candidate;
                break;
            }
        }
        if (sun == null)
            sun = new GameObject("Cold moonlight").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(0.43f, 0.48f, 0.78f);
        sun.intensity = 0.32f;
        sun.transform.rotation = Quaternion.Euler(27f, -36f, 0f);

        var camera = Camera.main;
        if (camera == null)
        {
            camera = FindAnyObjectByType<Camera>();
            if (camera == null)
                camera = new GameObject("Main Camera").AddComponent<Camera>();
        }
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.008f, 0.006f, 0.018f);
        camera.fieldOfView = 72f;
        camera.nearClipPlane = 0.08f;
        camera.farClipPlane = 150f;
        camera.transform.position = new Vector3(0f, 8.2f, -10f);
        var follow = camera.GetComponent<CameraFollow>();
        if (follow == null)
            follow = camera.gameObject.AddComponent<CameraFollow>();
        _cameraFollow = follow;
    }

    private void BuildCourse()
    {
        var ground = GameWorldBuilder.Material(new Color(0.018f, 0.025f, 0.035f));
        var track = GameWorldBuilder.Material(TrackColor);
        var edge = GameWorldBuilder.Material(TrackEdgeColor);
        var line = GameWorldBuilder.Material(new Color(0.58f, 0.12f, 0.27f), true);
        var fence = GameWorldBuilder.Material(DarkTeal);
        var wood = GameWorldBuilder.Material(new Color(0.045f, 0.032f, 0.045f));
        var deadWood = GameWorldBuilder.Material(new Color(0.075f, 0.045f, 0.065f));
        var graveStone = GameWorldBuilder.Material(new Color(0.105f, 0.105f, 0.15f));

        GameWorldBuilder.Primitive("Field", PrimitiveType.Cube, null,
            new Vector3(0f, -0.72f, 28f), new Vector3(76f, 1.25f, 84f), ground);
        GameWorldBuilder.Primitive("Race field", PrimitiveType.Cube, null,
            new Vector3(0f, -0.12f, 27f), new Vector3(21f, 0.22f, 58f), track);
        GameWorldBuilder.Primitive("Left track kerb", PrimitiveType.Cube, null,
            new Vector3(-10.15f, 0.025f, 27f), new Vector3(0.38f, 0.12f, 58f), edge, false);
        GameWorldBuilder.Primitive("Right track kerb", PrimitiveType.Cube, null,
            new Vector3(10.15f, 0.025f, 27f), new Vector3(0.38f, 0.12f, 58f), edge, false);

        for (var z = 4f; z <= 46f; z += 7f)
        {
            GameWorldBuilder.Primitive("Lane dash", PrimitiveType.Cube, null,
                new Vector3(0f, 0.012f, z), new Vector3(0.09f, 0.028f, 2.4f), edge, false);
        }

        BuildStripe("Start line", 1.9f, line);
        BuildStripe("Finish line", FinishZ, line);

        // Bare, crooked trees and leaning stones make the course feel abandoned.
        for (var i = 0; i < 8; i++)
        {
            var z = 1f + i * 7.2f;
            for (var side = -1; side <= 1; side += 2)
            {
                var x = side * (15f + (i % 2) * 1.8f);
                BuildDeadTree(x, z, wood, deadWood);
                var stoneX = side * 12.3f;
                var stone = GameWorldBuilder.Primitive("Leaning grave stone", PrimitiveType.Capsule, null,
                    new Vector3(stoneX, 0.78f, z + 2.1f), new Vector3(0.75f, 0.78f, 0.28f), graveStone, false);
                stone.transform.rotation = Quaternion.Euler(0f, side * (i * 17f % 22f), side * 7f);
            }
        }

        // Alternating solid shields create real, raycast-blocking cover pockets.
        var coverColors = new[]
        {
            GameWorldBuilder.Material(new Color(0.095f, 0.065f, 0.12f)),
            GameWorldBuilder.Material(new Color(0.14f, 0.045f, 0.075f)),
            GameWorldBuilder.Material(new Color(0.065f, 0.085f, 0.12f)),
            GameWorldBuilder.Material(new Color(0.13f, 0.07f, 0.115f))
        };
        var shieldZ = new[] { 12.5f, 24f, 35.5f, 45.4f };
        for (var i = 0; i < shieldZ.Length; i++)
        {
            var x = i % 2 == 0 ? -5.15f : 5.15f;
            var height = i == 3 ? 4.4f : 4.05f;
            var cover = GameWorldBuilder.Primitive("Cover barricade " + (i + 1), PrimitiveType.Cube, null,
                new Vector3(x, height * 0.5f, shieldZ[i]), new Vector3(5.6f, height, 2.1f), coverColors[i], true);
            GameWorldBuilder.Primitive("Cover face stripe", PrimitiveType.Cube, cover.transform,
                new Vector3(0f, -0.074f, -0.248f), new Vector3(1.02f, 0.04f, 0.022f), edge, false);
            GameWorldBuilder.Primitive("Cover top cap", PrimitiveType.Cube, cover.transform,
                new Vector3(0f, 0.131f, 0f), new Vector3(1.04f, 0.045f, 1.04f), fence, false);
        }

        // Side rails and gate posts frame the running corridor.
        for (var side = -1; side <= 1; side += 2)
        {
            GameWorldBuilder.Primitive("Boundary rail", PrimitiveType.Cube, null,
                new Vector3(side * 10.85f, 0.65f, 27f), new Vector3(0.28f, 1.25f, 56f), fence, true);
            for (var z = 1f; z <= 53f; z += 5.2f)
            {
                GameWorldBuilder.Primitive("Fence post", PrimitiveType.Cube, null,
                    new Vector3(side * 10.85f, 1.05f, z), new Vector3(0.48f, 2.1f, 0.48f), edge, true);
            }
        }

        BuildArch("Start arch", 1f, fence, edge, line, false);
    }

    private static void BuildStripe(string name, float z, Material material)
    {
        GameWorldBuilder.Primitive(name, PrimitiveType.Cube, null,
            new Vector3(0f, 0.035f, z), new Vector3(20.2f, 0.035f, 0.38f), material, false);
        for (var x = -9.5f; x <= 9.5f; x += 1.55f)
            GameWorldBuilder.Primitive(name + " marker", PrimitiveType.Cube, null,
                new Vector3(x, 0.056f, z), new Vector3(0.64f, 0.025f, 0.42f), GameWorldBuilder.Material(Color.white), false);
    }

    private static void BuildDeadTree(float x, float z, Material trunkMaterial, Material branchMaterial)
    {
        GameWorldBuilder.Primitive("Dead tree trunk", PrimitiveType.Capsule, null,
            new Vector3(x, 2.4f, z), new Vector3(0.18f, 1.25f, 0.18f), trunkMaterial, false);
        for (var side = -1; side <= 1; side += 2)
        {
            var branch = GameWorldBuilder.Primitive("Dead tree branch", PrimitiveType.Capsule, null,
                new Vector3(x + side * 0.54f, 3.85f, z), new Vector3(0.13f, 0.92f, 0.13f), branchMaterial, false);
            branch.transform.rotation = Quaternion.Euler(0f, 0f, -side * 39f);
            var twig = GameWorldBuilder.Primitive("Dead tree twig", PrimitiveType.Capsule, null,
                new Vector3(x + side * 1.05f, 4.72f, z), new Vector3(0.1f, 0.57f, 0.1f), trunkMaterial, false);
            twig.transform.rotation = Quaternion.Euler(0f, 0f, side * 47f);
        }
        var crown = GameWorldBuilder.Primitive("Dead tree crown", PrimitiveType.Capsule, null,
            new Vector3(x - 0.1f, 4.1f, z), new Vector3(0.15f, 1.05f, 0.15f), trunkMaterial, false);
        crown.transform.rotation = Quaternion.Euler(0f, 0f, 5f);
    }

    private static void BuildArch(string name, float z, Material dark, Material trim, Material glow, bool finish)
    {
        var height = finish ? 7.8f : 5.3f;
        var width = finish ? 14.4f : 19.6f;
        var x = finish ? 0f : 0f;
        var columnHeight = height;
        foreach (var side in new[] { -1, 1 })
        {
            GameWorldBuilder.Primitive(name + " column", PrimitiveType.Cube, null,
                new Vector3(x + side * width * 0.44f, columnHeight * 0.5f, z),
                new Vector3(finish ? 0.68f : 0.55f, columnHeight, 0.72f), dark, true);
            GameWorldBuilder.Primitive(name + " column trim", PrimitiveType.Cube, null,
                new Vector3(x + side * width * 0.44f, 0.62f, z - 0.38f),
                new Vector3(0.92f, 0.25f, 0.12f), trim, false);
        }
        GameWorldBuilder.Primitive(name + " crossbeam", PrimitiveType.Cube, null,
            new Vector3(x, height + 0.03f, z), new Vector3(width, 0.58f, 0.74f), dark, true);
        GameWorldBuilder.Primitive(name + " luminous band", PrimitiveType.Cube, null,
            new Vector3(x, height - 0.34f, z - 0.39f), new Vector3(width - 0.3f, 0.11f, 0.08f), glow, false);
    }

    private void BuildRunner()
    {
        var runnerObject = new GameObject("Runner");
        if (GameWorldBuilder.Root != null)
            runnerObject.transform.SetParent(GameWorldBuilder.Root, false);
        runnerObject.transform.position = new Vector3(0f, 0.04f, 1.4f);
        _runner = runnerObject.AddComponent<RunnerController>();
        _runner.Initialize(GameWorldBuilder.Material(new Color(0.88f, 0.29f, 0.22f)));
        _cameraFollow.Follow(runnerObject.transform);
    }

    private void BuildBallerina()
    {
        var box = GameWorldBuilder.Material(new Color(0.055f, 0.025f, 0.07f));
        var inset = GameWorldBuilder.Material(new Color(0.13f, 0.035f, 0.085f));
        var antiqueGold = GameWorldBuilder.Material(new Color(0.56f, 0.31f, 0.09f), true);

        GameWorldBuilder.Primitive("Music box base", PrimitiveType.Cube, null,
            new Vector3(0f, 0.92f, 56.2f), new Vector3(7.8f, 1.84f, 6.4f), box, true);
        GameWorldBuilder.Primitive("Music box front panel", PrimitiveType.Cube, null,
            new Vector3(0f, 1.05f, 52.91f), new Vector3(6.7f, 1.38f, 0.12f), inset, false);
        GameWorldBuilder.Primitive("Music box front trim", PrimitiveType.Cube, null,
            new Vector3(0f, 0.29f, 52.82f), new Vector3(7.5f, 0.12f, 0.1f), antiqueGold, false);
        for (var side = -1; side <= 1; side += 2)
        {
            GameWorldBuilder.Primitive("Music box corner", PrimitiveType.Cube, null,
                new Vector3(side * 3.72f, 1.02f, 56.2f), new Vector3(0.16f, 1.86f, 6.25f), antiqueGold, false);
            GameWorldBuilder.Primitive("Music box lid hinge", PrimitiveType.Cylinder, null,
                new Vector3(side * 3.1f, 1.88f, 58.83f), new Vector3(0.18f, 0.25f, 0.18f), antiqueGold, false);
        }

        var lid = GameWorldBuilder.Primitive("Open music box lid", PrimitiveType.Cube, null,
            new Vector3(0f, 4.05f, 59.17f), new Vector3(7.25f, 4.25f, 0.38f), box, false);
        lid.transform.rotation = Quaternion.Euler(-8f, 0f, 0f);
        GameWorldBuilder.Primitive("Lid velvet inset", PrimitiveType.Cube, null,
            new Vector3(0f, 4.06f, 58.94f), new Vector3(6.72f, 3.75f, 0.12f), inset, false);
        GameWorldBuilder.Primitive("Lid gold ornament", PrimitiveType.Sphere, null,
            new Vector3(0f, 4.15f, 58.78f), new Vector3(1.6f, 1.65f, 0.16f), antiqueGold, false);

        GameWorldBuilder.Primitive("Rotating music box turntable", PrimitiveType.Cylinder, null,
            new Vector3(0f, 1.98f, 56.1f), new Vector3(4.35f, 0.18f, 3.7f), antiqueGold, false);
        GameWorldBuilder.Primitive("Turntable velvet", PrimitiveType.Cylinder, null,
            new Vector3(0f, 2.14f, 56.1f), new Vector3(3.95f, 0.09f, 3.3f), inset, false);

        var pivot = new GameObject("Ballerina music box spinner").transform;
        if (GameWorldBuilder.Root != null)
            pivot.SetParent(GameWorldBuilder.Root, false);
        pivot.position = new Vector3(0f, 2.2f, 56.1f);
        _ballerina = pivot.gameObject.AddComponent<BallerinaMusicBox>();

        if (ballerinaPrefab != null)
        {
            var model = Instantiate(ballerinaPrefab, pivot, false);
            model.name = "Imported ballerina model";
            model.transform.localPosition = Vector3.zero;
            _ballerina.ApplySpinPose(model, ballerinaSpinPose);
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                for (var i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                var targetHeight = 8.6f;
                var scale = targetHeight / Mathf.Max(0.01f, bounds.size.y);
                model.transform.localScale *= scale;
                bounds = renderers[0].bounds;
                for (var i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                model.transform.position += new Vector3(-bounds.center.x, pivot.position.y - bounds.min.y, 56.1f - bounds.center.z);
                _ballerina.SetHeadHeight(targetHeight * 0.84f);
            }
        }
        else
        {
            Debug.LogError("Ballerina prefab is not assigned. Rebuild the preview with the Red Light Game menu.");
            _ballerina.SetHeadHeight(7.2f);
        }

        var glow = new GameObject("Music box violet glow").transform;
        if (GameWorldBuilder.Root != null)
            glow.SetParent(GameWorldBuilder.Root, false);
        glow.position = new Vector3(0f, 4.4f, 55.2f);
        var light = glow.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.58f, 0.08f, 0.3f);
        light.intensity = 2.8f;
        light.range = 19f;
    }


    private void BuildFinishGate()
    {
        var dark = GameWorldBuilder.Material(DarkTeal);
        var trim = GameWorldBuilder.Material(TrackEdgeColor);
        var glow = GameWorldBuilder.Material(new Color(0.78f, 0.12f, 0.32f), true);
        BuildArch("Finish arch", FinishZ, dark, trim, glow, true);

        var sign = GameWorldBuilder.Primitive("Finish sign", PrimitiveType.Cube, null,
            new Vector3(0f, 7.08f, FinishZ), new Vector3(6.2f, 1.2f, 0.28f), dark, false);
        var textObject = new GameObject("Finish lettering");
        if (GameWorldBuilder.Root != null)
            textObject.transform.SetParent(GameWorldBuilder.Root, false);
        textObject.transform.position = new Vector3(0f, 7.06f, FinishZ - 0.2f);
        textObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var text = textObject.AddComponent<TextMesh>();
        text.text = "FINISH";
        text.fontSize = 110;
        text.characterSize = 0.055f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color(1f, 0.43f, 0.58f);

        GameWorldBuilder.Primitive("Finish platform", PrimitiveType.Cube, null,
            new Vector3(0f, -0.02f, 49.8f), new Vector3(17f, 0.12f, 5.2f), GameWorldBuilder.Material(new Color(0.12f, 0.045f, 0.075f)), false);
    }

    private void BuildNotes()
    {
        var gold = GameWorldBuilder.Material(NoteGold, true);
        for (var index = 0; index < SpawnedNoteCount; index++)
        {
            var noteObject = new GameObject("Golden music note " + (index + 1).ToString("00"));
            if (GameWorldBuilder.Root != null)
                noteObject.transform.SetParent(GameWorldBuilder.Root, false);
            noteObject.transform.position = GetNoteSeedPosition(index);
            var note = noteObject.AddComponent<CollectibleNote>();
            note.Initialize(this, gold, index);
            _notes.Add(note);
        }
    }

    private void EnsureNotePool()
    {
        var preview = GameObject.Find("Generated Game World");
        var parent = preview != null ? preview.transform : GameWorldBuilder.Root;
        if (parent != null)
            GameWorldBuilder.Root = parent;

        var gold = GameWorldBuilder.Material(NoteGold, true);
        while (_notes.Count < SpawnedNoteCount)
        {
            var index = _notes.Count;
            var noteObject = new GameObject("Golden music note " + (index + 1).ToString("00"));
            if (parent != null)
                noteObject.transform.SetParent(parent, false);
            noteObject.transform.position = GetNoteSeedPosition(index);
            var note = noteObject.AddComponent<CollectibleNote>();
            note.Initialize(this, gold, index);
            _notes.Add(note);
        }
    }

    private Vector3 GetNoteSeedPosition(int index)
    {
        var lanes = new[] { -7f, 0f, 7f };
        var row = index / lanes.Length;
        var lane = index % lanes.Length;
        var x = lanes[(lane + row % 2) % lanes.Length];
        var lastRow = Mathf.Max(1, (SpawnedNoteCount / lanes.Length) - 1);
        var z = Mathf.Lerp(6.4f, 44.8f, row / (float)lastRow);
        return new Vector3(x, 0f, z);
    }

    public Vector3 GetRandomNoteSpawnPosition(CollectibleNote requester)
    {
        var previous = requester != null ? requester.transform.position : Vector3.zero;
        previous.y = 0f;

        for (var attempt = 0; attempt < 64; attempt++)
        {
            var candidate = new Vector3(Random.Range(-8.6f, 8.6f), 0f, Random.Range(5.5f, 45.5f));
            if (requester != null && (candidate - previous).sqrMagnitude < 16f)
                continue;
            if (IsInsideCover(candidate))
                continue;

            var overlapsAnotherNote = false;
            foreach (var note in _notes)
            {
                if (note == null || note == requester || !note.IsAvailable)
                    continue;

                var otherPosition = note.transform.position;
                otherPosition.y = 0f;
                if ((candidate - otherPosition).sqrMagnitude < 4.4f)
                {
                    overlapsAnotherNote = true;
                    break;
                }
            }

            if (!overlapsAnotherNote)
                return candidate;
        }

        return new Vector3(Random.Range(-8.6f, 8.6f), 0f, Random.Range(5.5f, 45.5f));
    }

    private bool IsInsideCover(Vector3 position)
    {
        // Original barricades
        if ((Mathf.Abs(position.x + 5.15f) < 2.95f && Mathf.Abs(position.z - 12.5f) < 1.3f)
            || (Mathf.Abs(position.x - 5.15f) < 2.95f && Mathf.Abs(position.z - 24f) < 1.3f)
            || (Mathf.Abs(position.x + 5.15f) < 2.95f && Mathf.Abs(position.z - 35.5f) < 1.3f)
            || (Mathf.Abs(position.x - 5.15f) < 2.95f && Mathf.Abs(position.z - 45.4f) < 1.3f))
            return true;

        // Teddy bears
        foreach (var teddy in _teddies)
        {
            if (teddy == null)
                continue;
            var p = teddy.transform.position;
            var dx = position.x - p.x;
            var dz = position.z - p.z;
            if (dx * dx + dz * dz < 2.5f * 2.5f)
                return true;
        }

        return false;
    }

    private void BuildAudio()
    {
        // Music source: paused/resumed between phases.
        _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 0f;
        _audio.volume = 0.72f;

        // Separate source for one-shot effects so pausing the music never swallows them.
        _sfx = gameObject.AddComponent<AudioSource>();
        _sfx.playOnAwake = false;
        _sfx.spatialBlend = 0f;
        _sfx.volume = 0.72f;

        _greenMusic = Resources.Load<AudioClip>("Music/GreenLightSong");
        if (_greenMusic == null)
            Debug.LogWarning("Green light song not found. Put an audio file at Assets/Resources/Music/GreenLightSong.");

        _greenTone = CreateTone("Green signal", new[] { 740f, 988f }, 0.42f);
        _redTone = CreateTone("Red signal", new[] { 220f, 165f }, 0.48f);
        _hitTone = CreateTone("Penalty signal", new[] { 118f, 82f }, 0.36f);
    }

    private void BuildHud()
    {
        _hud = GameHud.Create(this);
    }

    public void StartGame()
    {
        RestartRound();
    }

    public void PauseGame()
    {
        if (!_playing || _paused)
            return;

        _paused = true;
        Time.timeScale = 0f;
        _audio.Pause();
        _sfx.Pause();
        if (_cameraFollow != null)
            _cameraFollow.SetGameplayCursor(false);
        _hud.ShowPauseMenu();
    }

    public void ResumeGame()
    {
        if (!_paused)
            return;

        _paused = false;
        Time.timeScale = 1f;
        if (_phase == SignalPhase.Green && _musicStarted)
            _audio.UnPause();
        _sfx.UnPause();
        if (_cameraFollow != null)
            _cameraFollow.SetGameplayCursor(true);
        _hud.HideMenus();
    }

    public void ReturnToMainMenu()
    {
        _playing = false;
        _paused = false;
        _atMainMenu = true;
        Time.timeScale = 0f;
        _audio.Stop();
        _sfx.Stop();
        _musicStarted = false;
        if (_clock != null)
            _clock.Hide();
        if (_ballerina != null && _runner != null)
            _ballerina.StopSpinning(_runner.Position);
        if (_cameraFollow != null)
            _cameraFollow.SetGameplayCursor(false);
        if (_hud != null)
        {
            _hud.HideEndScreen();
            _hud.ShowMainMenu();
        }
    }

    private void RestartRound()
    {
        Time.timeScale = 1f;
        _atMainMenu = false;
        _paused = false;
        _timeRemaining = 90f;
        _health = 3;
        _noteCount = 0;
        _playing = true;
        _nextPenaltyTime = 0f;
        _runner.ResetRunner();
        if (_cameraFollow != null)
            _cameraFollow.ResetLook();
        foreach (var note in _notes)
            note.ResetNote();
        if (_clock != null)
            _clock.Hide();
        ScheduleNextClock();
        _hud.HideEndScreen();
        _hud.HideMenus();
        if (_cameraFollow != null)
            _cameraFollow.SetGameplayCursor(true);

        // New round: start the song from the beginning.
        _audio.Stop();
        _sfx.Stop();
        _musicStarted = false;

        EnterGreen();
        _phaseTime = Mathf.Max(_phaseTime, 4f); // keep the very first green fair
        _hud.UpdateRound(_timeRemaining, _health, _noteCount, 0f);
    }

    private static float RandomGreenDuration()
    {
        var roll = Random.value;
        // Minimum is above SlowdownSeconds so the slow-down warning never starts at the very beginning.
        if (roll < 0.25f) return Random.Range(3.5f, 5f);    // short
        if (roll < 0.75f) return Random.Range(5f, 7.5f);    // normal
        return Random.Range(7.5f, 10f);                     // long run
    }

    private void UpdateMusicSlowdown()
    {
        if (_phase != SignalPhase.Green || !_audio.isPlaying)
            return;

        if (_phaseTime > SlowdownSeconds)
        {
            _audio.pitch = 1f;
            return;
        }

        var t = 1f - Mathf.Clamp01(_phaseTime / SlowdownSeconds);
        _audio.pitch = Mathf.Lerp(1f, SlowdownMinPitch, t);
    }

    private void EnterGreen()
    {
        _phase = SignalPhase.Green;
        _phaseTime = RandomGreenDuration();
        _audio.pitch = 1f;

        if (_greenMusic != null)
        {
            _audio.clip = _greenMusic;
            _audio.loop = true;
            if (_musicStarted)
                _audio.UnPause();
            else
            {
                _audio.Play();
                _musicStarted = true;
            }
        }

        _ballerina.SetSpinning(true);
        _sfx.PlayOneShot(_greenTone, 0.45f);
        _hud.SetPhase(true);
    }

    private void EnterRed()
    {
        _phase = SignalPhase.Red;
        _phaseTime = Random.Range(2f, 4.5f);
        _audio.Pause();
        _ballerina.StopSpinning(_runner.Position);
        _sfx.PlayOneShot(_redTone, 0.78f);
        _hud.SetPhase(false);
        _nextVisionCheck = Time.time + 0.04f;
    }

    private bool CanBallerinaSeeRunner()
    {
        var origin = _ballerina.HeadPosition;
        var samples = _runner.GetVisionSamplePoints();
        var visible = 0;

        for (var i = 0; i < samples.Length; i++)
        {
            var offset = samples[i] - origin;
            var distance = offset.magnitude + 0.12f;
            var seen = Physics.Raycast(origin, offset.normalized, out var hit, distance,
                           Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                       && hit.collider.GetComponentInParent<RunnerController>() == _runner;

            Debug.DrawLine(origin, samples[i], seen ? Color.red : Color.green, 0.1f);
            if (seen)
                visible++;
        }

        return visible >= VisiblePointsToBeSeen;
    }

    private void ApplyRedLightPenalty()
    {
        if (Time.time < _nextPenaltyTime)
            return;

        _health--;
        _nextPenaltyTime = Time.time + 1.55f;
        _runner.ApplyPenalty(0.92f);
        _sfx.PlayOneShot(_hitTone, 0.9f);
        _hud.ShowHit();
        if (_health <= 0)
        {
            EndRound(false, "CAUGHT MOVING", "The ballerina saw you move. You found " + _noteCount + " of " + TotalNotes + " golden notes.");
        }
    }

    public void CollectNote()
    {
        if (!_playing || _noteCount >= TotalNotes)
            return;
        _noteCount++;
        _hud.UpdateRound(_timeRemaining, _health, _noteCount, Mathf.Clamp01(_runner.Position.z / FinishZ));
        _sfx.PlayOneShot(_greenTone, 0.2f);
    }

    private void BuildClock()
    {
        var clockObject = new GameObject("Bonus time clock");
        if (GameWorldBuilder.Root != null)
            clockObject.transform.SetParent(GameWorldBuilder.Root, false);
        _clock = clockObject.AddComponent<ClockPickup>();
        _clock.Initialize(this);
    }

    private void ScheduleNextClock()
    {
        _nextClockAt = Time.time + Random.Range(ClockMinInterval, ClockMaxInterval);
    }

    private void SpawnClock()
    {
        _clock.Spawn(GetRandomNoteSpawnPosition(null));
    }

    public void CollectClock()
    {
        if (!_playing)
            return;
        _timeRemaining += ClockBonusSeconds;
        _sfx.PlayOneShot(_greenTone, 0.5f);
        ScheduleNextClock();
        _hud.UpdateRound(_timeRemaining, _health, _noteCount, Mathf.Clamp01(_runner.Position.z / FinishZ));
    }

    public void ClockExpired()
    {
        ScheduleNextClock();
    }

    private void EndRound(bool victory, string title, string message)
    {
        if (!_playing)
            return;
        _playing = false;
        _paused = false;
        _atMainMenu = false;
        Time.timeScale = 1f;
        if (_clock != null)
            _clock.Hide();
        _audio.Stop();
        _musicStarted = false;
        if (_cameraFollow != null)
            _cameraFollow.SetGameplayCursor(false);
        _ballerina.StopSpinning(_runner.Position);
        _hud.ShowEndScreen(victory, title, message);
    }

    private static AudioClip CreateTone(string name, float[] frequencies, float duration)
    {
        const int sampleRate = 22050;
        var count = Mathf.RoundToInt(sampleRate * duration);
        var samples = new float[count];
        for (var i = 0; i < count; i++)
        {
            var t = i / (float)sampleRate;
            var envelope = Mathf.Exp(-4.5f * t) * Mathf.Clamp01((duration - t) * 24f);
            var value = 0f;
            foreach (var frequency in frequencies)
                value += Mathf.Sin(2f * Mathf.PI * frequency * t) / frequencies.Length;
            samples[i] = value * envelope * 0.55f;
        }
        var clip = AudioClip.Create(name, count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
