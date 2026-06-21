using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Platformer.Bootstrap;
using Platformer.Player;

namespace Platformer.EditorTools
{
    /// <summary>
    /// Editor conveniences for spinning up a playable scene without manual setup.
    /// </summary>
    public static class PlatformerMenu
    {
        [MenuItem("Tools/Platformer/Build Test Scene", priority = 0)]
        public static void BuildTestScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameBootstrap");
            go.AddComponent<GameBootstrap>();
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Platformer] Test scene ready. If you haven't yet, run Tools > Platformer > Setup URP Pipeline. Then press Play.");
        }

        [MenuItem("Tools/Platformer/Add Bootstrap To Active Scene", priority = 1)]
        public static void AddBootstrap()
        {
            var go = new GameObject("GameBootstrap");
            go.AddComponent<GameBootstrap>();
            Selection.activeGameObject = go;
            Undo.RegisterCreatedObjectUndo(go, "Add GameBootstrap");
        }

        [MenuItem("Tools/Platformer/Create Movement Config Asset", priority = 20)]
        public static void CreateConfig()
        {
            var config = ScriptableObject.CreateInstance<MovementConfig>();
            const string dir = "Assets/Settings";
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets", "Settings");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{dir}/MovementConfig.asset");
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);
            Debug.Log($"[Platformer] Created MovementConfig at {path}");
        }
    }
}
