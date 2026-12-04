using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CameraFollow : MonoBehaviour
{
    private const float StandingEyeHeight = 2.58f;
    private const float CrouchedEyeHeight = 1.98f;
    private const float LookSensitivity = 0.11f;

    private Transform _target;
    private RunnerController _runner;
    private float _yaw;
    private float _pitch;

    public void Follow(Transform target)
    {
        _target = target;
        _runner = target != null ? target.GetComponent<RunnerController>() : null;
        _yaw = target != null ? target.eulerAngles.y : 0f;
        _pitch = 0f;
        if (_runner != null)
            _runner.SetFirstPersonVisibility(false);
        SetGameplayCursor(false);
        SnapToTarget();
    }

    public void SetGameplayCursor(bool inGameplay)
    {
        if (!Application.isPlaying)
            return;
        Cursor.lockState = inGameplay ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !inGameplay;
    }

    public void ResetLook()
    {
        if (_target == null)
            return;
        _yaw = _target.eulerAngles.y;
        _pitch = 0f;
        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (_target == null)
            return;

        if (Application.isPlaying && Time.timeScale > 0f && Mouse.current != null)
        {
            var lookDelta = Mouse.current.delta.ReadValue();
            _yaw += lookDelta.x * LookSensitivity;
            _pitch = Mathf.Clamp(_pitch - lookDelta.y * LookSensitivity, -70f, 70f);
        }

        _target.rotation = Quaternion.Euler(0f, _yaw, 0f);
        SnapToTarget();
    }

    private void SnapToTarget()
    {
        if (_target == null)
            return;

        var eyeHeight = _runner != null && _runner.IsCrouching ? CrouchedEyeHeight : StandingEyeHeight;
        var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        transform.SetPositionAndRotation(_target.position + Vector3.up * eyeHeight, rotation);
    }

    private void OnDisable()
    {
        SetGameplayCursor(false);
    }
}
