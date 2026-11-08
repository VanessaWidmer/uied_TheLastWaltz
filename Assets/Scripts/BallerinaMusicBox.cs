using UnityEngine;

public sealed class BallerinaMusicBox : MonoBehaviour
{
    [SerializeField] private float headHeight = 7.2f;
    [SerializeField] private float spinSpeed = 165f;
    private bool _spinning;

    public Vector3 HeadPosition => transform.position + Vector3.up * headHeight;

    private void Update()
    {
        if (_spinning)
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }

    public void SetHeadHeight(float height)
    {
        headHeight = Mathf.Max(1f, height);
    }

    public void SetSpinning(bool spinning)
    {
        _spinning = spinning;
    }

    public void ApplySpinPose(GameObject ballerinaModel, AnimationClip pose)
    {
        if (ballerinaModel == null || pose == null)
            return;

        var modelTransform = ballerinaModel.transform;
        var localPosition = modelTransform.localPosition;
        var localRotation = modelTransform.localRotation;
        var localScale = modelTransform.localScale;

        pose.SampleAnimation(ballerinaModel, 0f);

        // Preserve the placement and scale used to fit the imported model onto the box.
        modelTransform.localPosition = localPosition;
        modelTransform.localRotation = localRotation;
        modelTransform.localScale = localScale;
    }

    public void StopSpinning(Vector3 playerPosition)
    {
        _spinning = false;
        var direction = playerPosition - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }
}
