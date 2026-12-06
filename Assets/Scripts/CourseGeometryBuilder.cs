using UnityEngine;

public static class CourseGeometryBuilder
{
    private static readonly Color TrackColor = new Color(0.085f, 0.065f, 0.105f);
    private static readonly Color TrackEdgeColor = new Color(0.34f, 0.16f, 0.25f);
    private static readonly Color DarkTeal = new Color(0.025f, 0.035f, 0.055f);

    public static void BuildCourse(float finishZ)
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
        BuildStripe("Finish line", finishZ, line);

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

    public static void BuildFinishGate(float finishZ)
    {
        var dark = GameWorldBuilder.Material(DarkTeal);
        var trim = GameWorldBuilder.Material(TrackEdgeColor);
        var glow = GameWorldBuilder.Material(new Color(0.78f, 0.12f, 0.32f), true);
        BuildArch("Finish arch", finishZ, dark, trim, glow, true);

        var sign = GameWorldBuilder.Primitive("Finish sign", PrimitiveType.Cube, null,
            new Vector3(0f, 7.08f, finishZ), new Vector3(6.2f, 1.2f, 0.28f), dark, false);
        var textObject = new GameObject("Finish lettering");
        if (GameWorldBuilder.Root != null)
            textObject.transform.SetParent(GameWorldBuilder.Root, false);
        textObject.transform.position = new Vector3(0f, 7.06f, finishZ - 0.2f);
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
}
