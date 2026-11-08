using UnityEngine;

public sealed class CameraFollow : MonoBehaviour
{
    private Transform _target;
    private Vector3 _velocity;
    private Vector3 _offset = new Vector3(0f, 8.2f, -11.5f);

    public void Follow(Transform target) => _target = target;

    private void LateUpdate()
    {
        if (_target == null)
            return;

        var desired = _target.position + _offset;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, 0.22f);
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(_target.position + new Vector3(0f, 1.15f, 6.2f) - transform.position, Vector3.up),
            Time.deltaTime * 5f);
    }
}
