using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class RedLightSceneBuilder
{
    private const string BallerinaModelPath = "Assets/Models/ballora-fnaf-ar-special-delivery/source/BalloraPrefab (merge).fbx";

    static RedLightSceneBuilder()
    {
        EditorApplication.delayCall += PopulateEmptyStarterScene;
    }

    [MenuItem("Red Light Game/Build Scene Preview")]
    private static void BuildScenePreview()
    {
        var manager = Object.FindAnyObjectByType<RedLightGameManager>();
        if (manager == null)
        {
            var managerObject = new GameObject("Red Light Game");
            Undo.RegisterCreatedObjectUndo(managerObject, "Create Red Light Game");
            manager = managerObject.AddComponent<RedLightGameManager>();
        }

        var ballerina = AssetDatabase.LoadAssetAtPath<GameObject>(BallerinaModelPath);
        if (ballerina == null)
        {
            Debug.LogError("Could not load the ballerina model at " + BallerinaModelPath);
            return;
        }
        var importedAssets = AssetDatabase.LoadAllAssetsAtPath(BallerinaModelPath);
        AnimationClip glimpsePose = null;
        foreach (var importedAsset in importedAssets)
        {
            if (importedAsset is AnimationClip clip && clip.name == "Ballora--Glimpse")
            {
                glimpsePose = clip;
                break;
            }
        }
        if (glimpsePose == null)
        {
            Debug.LogError("Could not find the Ballora--Glimpse animation clip in " + BallerinaModelPath);
            return;
        }

        manager.ballerinaPrefab = ballerina;
        manager.ballerinaSpinPose = glimpsePose;
        EditorUtility.SetDirty(manager);

        manager.BuildEditorPreview();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = GameWorldBuilder.Root.gameObject;
        FrameGeneratedCourse();
        Debug.Log("Red Light Game: haunted ballerina scene rebuilt with the Glimpse pose. Save the scene to keep the changes.");
    }

    private static void PopulateEmptyStarterScene()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity" || Object.FindAnyObjectByType<RedLightGameManager>() != null)
            return;

        BuildScenePreview();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Red Light Game: populated and saved SampleScene so the course is visible in Edit mode.");
    }

    private static void FrameGeneratedCourse()
    {
        if (SceneView.lastActiveSceneView == null || GameWorldBuilder.Root == null)
            return;

        var renderers = GameWorldBuilder.Root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return;

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        SceneView.lastActiveSceneView.Frame(bounds, false);
    }
}
