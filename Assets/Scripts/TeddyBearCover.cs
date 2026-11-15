using UnityEngine;

/// <summary>Marks an object as cover. Guarantees a solid, raycast-visible collider.</summary>
public sealed class TeddyBearCover : MonoBehaviour
{
    private void Awake()
    {
        EnsureSolidCollider();
    }

    private void EnsureSolidCollider()
    {
        // Make sure nothing sits on the Ignore Raycast layer.
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.gameObject.layer == 2)
                t.gameObject.layer = 0;
        }

        // Turn any trigger colliders into solid ones.
        var hasSolid = false;
        foreach (var c in GetComponentsInChildren<Collider>(true))
        {
            c.isTrigger = false;
            c.enabled = true;
            hasSolid = true;
        }
        if (hasSolid)
            return;

        // No colliders at all: add a mesh collider per mesh.
        foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh != null)
                filter.gameObject.AddComponent<MeshCollider>();
        }
    }
}