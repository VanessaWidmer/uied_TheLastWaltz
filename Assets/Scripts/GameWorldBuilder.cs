using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Small runtime-only primitive factory used to keep the prototype asset-free.</summary>
public static class GameWorldBuilder
{
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    public static Transform Root { get; set; }

    public static Material Material(Color color, bool emissive = false)
    {
        var c = (Color32)color;
        var key = $"{c.r}_{c.g}_{c.b}_{c.a}_{emissive}_{(Application.isPlaying ? "Play" : "Edit")}";
        if (Materials.TryGetValue(key, out var cached))
            return cached;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EnsureMaterialFolder();
            var assetPath = "Assets/Generated/Materials/" + key + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                Materials[key] = existing;
                return existing;
            }
        }
#endif

        var shader = Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
            ?? Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Standard")
            ?? Shader.Find("Unlit/Color");
        var material = new Material(shader) { color = color };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.65f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            AssetDatabase.CreateAsset(material, "Assets/Generated/Materials/" + key + ".mat");
            Materials[key] = material;
            return material;
        }
#endif

        Materials[key] = material;
        return material;
    }

#if UNITY_EDITOR
    private static void EnsureMaterialFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder("Assets/Generated/Materials"))
            AssetDatabase.CreateFolder("Assets/Generated", "Materials");
    }
#endif

    public static GameObject Primitive(string name, PrimitiveType type, Transform parent,
        Vector3 position, Vector3 scale, Material material, bool keepCollider = true)
    {
        if (parent == null)
            parent = Root;

        var item = GameObject.CreatePrimitive(type);
        item.name = name;
        var itemTransform = item.transform;
        if (parent != null)
        {
            itemTransform.SetParent(parent, false);
            itemTransform.localPosition = position;
        }
        else
        {
            itemTransform.position = position;
        }
        itemTransform.localScale = scale;

        var renderer = item.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;

        if (!keepCollider)
        {
            var collider = item.GetComponent<Collider>();
            if (collider != null)
#if UNITY_EDITOR
            {
                if (Application.isPlaying)
                    Object.Destroy(collider);
                else
                    collider.enabled = false;
            }
#else
                Object.Destroy(collider);
#endif
        }

        return item;
    }
}
