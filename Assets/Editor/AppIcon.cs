// Sets the app icon from Assets/Icons/AppIcon.png (1024x1024, no transparency, as Apple requires).
// Runs when the editor opens, before local builds and in the cloud build's pre-export step, so the icon
// is always set even though ProjectSettings may not have it saved.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ThinkFuel.Editor
{
    public static class AppIcon
    {
        public const string IconPath = "Assets/Icons/AppIcon.png";

        public static void EnsureIcon()
        {
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceSynchronousImport);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (tex == null) { Debug.LogWarning("[Think Fuel] App icon not found at " + IconPath); return; }

            // Default icon: Unity scales it for every size it needs.
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);

            // Fill every iOS slot too (including the 1024 App Store icon), so nothing is left blank.
            foreach (IconKind kind in new[] { IconKind.Application, IconKind.Settings, IconKind.Notification, IconKind.Spotlight, IconKind.Store })
            {
                int n = PlayerSettings.GetIconSizes(NamedBuildTarget.iOS, kind).Length;
                if (n > 0) PlayerSettings.SetIcons(NamedBuildTarget.iOS, Enumerable.Repeat(tex, n).ToArray(), kind);
            }
            Debug.Log("[Think Fuel] App icon set.");
        }
    }

    /// <summary>Imports icons at full quality: no compression, no mipmaps, no resizing.</summary>
    public class AppIconImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Icons/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 2048;
            ti.isReadable = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
        }
    }
}
