using UnityEngine;

public static class BallerinaSceneBuilder
{
    public static BallerinaMusicBox Build(GameObject ballerinaPrefab, AnimationClip ballerinaSpinPose)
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
        var ballerina = pivot.gameObject.AddComponent<BallerinaMusicBox>();

        if (ballerinaPrefab != null)
        {
            var model = Object.Instantiate(ballerinaPrefab, pivot, false);
            model.name = "Imported ballerina model";
            model.transform.localPosition = Vector3.zero;
            ballerina.ApplySpinPose(model, ballerinaSpinPose);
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
                ballerina.SetHeadHeight(targetHeight * 0.84f);
            }
        }
        else
        {
            Debug.LogError("Ballerina prefab is not assigned. Rebuild the preview with the Red Light Game menu.");
            ballerina.SetHeadHeight(7.2f);
        }

        var glow = new GameObject("Music box violet glow").transform;
        if (GameWorldBuilder.Root != null)
            glow.SetParent(GameWorldBuilder.Root, false);
        glow.position = new Vector3(0f, 4.4f, 55.2f);
        var light = glow.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.58f, 0.08f, 0.3f);
        light.intensity = 3.6f;
        light.range = 22f;
        return ballerina;
    }
}
