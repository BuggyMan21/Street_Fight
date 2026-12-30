using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScene
{
    public static string CreateAndSave()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 3.6f;
        cam.backgroundColor = VibeFighter.FighterPalette.BackdropDim;
        cam.clearFlags = CameraClearFlags.SolidColor;
        camGo.transform.position = new Vector3(7.2f, 0f, -10f);
        camGo.AddComponent<AudioListener>();

        var urpType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
        if (urpType != null) camGo.AddComponent(urpType);

        var flowGo = new GameObject("GameFlow");
        var flow = flowGo.AddComponent<VibeFighter.GameFlowController>();

        var reg = AssetDatabase.LoadAssetAtPath<VibeFighter.GameAssetRegistry>("Assets/GameAssets/GameAssetRegistry.asset");
        if (reg == null)
        {
            throw new System.Exception("Missing Assets/GameAssets/GameAssetRegistry.asset. Run SetupAssets.RunAll first.");
        }

        var so = new SerializedObject(flow);
        so.FindProperty("assetRegistry").objectReferenceValue = reg;
        so.ApplyModifiedPropertiesWithoutUndo();

        const string scenePath = "Assets/Scenes/StreetFighter.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };
        AssetDatabase.SaveAssets();

        return $"Saved {scenePath} and set as Build Settings scene 0. Registry fighters={reg.fighters.Count}, uiSprites={reg.uiSprites.Count}, stageProps={reg.stageProps.Count}.";
    }
}
