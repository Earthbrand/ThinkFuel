// Makes sure the project has its one scene (Assets/Scenes/Main.unity) and that it's in the build.
// Runs when the project opens and before every build, so nothing has to be set up by hand.
// The scene is just a camera: the app builds its whole interface from code when it starts.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThinkFuel.Editor
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";

        public const string UrpPath = "Assets/Settings/ThinkFuel-URP.asset", RendererPath = "Assets/Settings/ThinkFuel-Renderer.asset";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureUrp();
                EnsureMainScene();
                AppIcon.EnsureIcon();
                EnsureNoUnitySplash();
            };
        }

        /// <summary>The OrbitNorth intro is the only splash: Unity's own splash screen is turned off
        /// (needs a Unity Pro/Plus licence, which this studio has).</summary>
        public static void EnsureNoUnitySplash()
        {
            if (PlayerSettings.SplashScreen.show || PlayerSettings.SplashScreen.showUnityLogo)
            {
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SplashScreen.showUnityLogo = false;
                Debug.Log("[Think Fuel] Unity splash screen turned off (the OrbitNorth intro plays instead).");
            }
        }

        /// <summary>Uses the Universal Render Pipeline (URP), since Unity has deprecated the Built-In pipeline.
        /// The game is all 2D interface, so the default URP settings are fine.</summary>
        public static void EnsureUrp()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            if (asset == null)
            {
                Directory.CreateDirectory("Assets/Settings");
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
                asset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(asset, UrpPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Think Fuel: switched to the Universal Render Pipeline (" + UrpPath + ")");
            }
            // Quality levels have no pipeline of their own in a new project, so they all use this default.
            if (GraphicsSettings.defaultRenderPipeline != asset) GraphicsSettings.defaultRenderPipeline = asset;
        }

        public static void EnsureMainScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("Think Fuel: created " + ScenePath);
            }
            if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath && s.enabled))
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
