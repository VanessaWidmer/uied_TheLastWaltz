using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class CreepyAtmosphereBuilder
{
    private static readonly Color BallerinaSpotColor = new Color(0.76f, 0.83f, 1f);

    public static void Apply()
    {
        EnableCameraPostProcessing();
        EnhanceBallerinaSpotlight();
    }

    private static void EnableCameraPostProcessing()
    {
        var camera = Camera.main;
        if (camera != null)
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
    }

    private static void EnhanceBallerinaSpotlight()
    {
        Light spotlight = null;
        var lights = Object.FindObjectsByType<Light>();
        foreach (var candidate in lights)
        {
            if (candidate.type == LightType.Spot && candidate.gameObject.name.Contains("Spot Light"))
            {
                spotlight = candidate;
                break;
            }
        }

        if (spotlight == null)
        {
            var spotObject = new GameObject("Ballerina Spotlight");
            spotObject.transform.SetPositionAndRotation(new Vector3(0f, 17.9f, 56.85f), Quaternion.Euler(90f, 0f, 0f));
            spotlight = spotObject.AddComponent<Light>();
        }

        spotlight.type = LightType.Spot;
        spotlight.color = BallerinaSpotColor;
        spotlight.intensity = Mathf.Max(spotlight.intensity, 520f);
        spotlight.range = 42f;
        spotlight.spotAngle = 44f;
        spotlight.shadows = LightShadows.Soft;
        spotlight.shadowStrength = 0.5f;
    }
}
