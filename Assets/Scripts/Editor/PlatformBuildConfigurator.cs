#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace TrafficTown2D.Editor
{
    /// <summary>
    /// Configures WebGL (Gzip + DecompressionFallback + TrafficTownPWA template + RunInBackground)
    /// and Android (com.vitpune.traffictown2d, API 24+, Auto target, IL2CPP, ARM64) PlayerSettings.
    /// </summary>
    public static class PlatformBuildConfigurator
    {
        [MenuItem("TrafficTown/Configure WebGL & Android Settings")]
        public static void ConfigurePlatformSettings()
        {
            ApplySettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[PlatformBuildConfigurator] Configured WebGL & Android PlayerSettings and synced build scenes.");
        }

        /// <summary>Safe non-interactive entry point usable via Unity CLI (-executeMethod).</summary>
        public static void ConfigureForCI()
        {
            ApplySettings();
            AssetDatabase.SaveAssets();
        }

        private static void ApplySettings()
        {
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Android Configuration
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.vitpune.traffictown2d");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // WebGL Configuration
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.WebGL, "com.vitpune.traffictown2d");
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:TrafficTownPWA";

            // Custom App Icon
            Texture2D appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/AppIcon_TrafficTown2D.png");
            if (appIcon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { appIcon }, IconKind.Any);
                foreach (var kind in new[] { UnityEditor.Android.AndroidPlatformIconKind.Adaptive, UnityEditor.Android.AndroidPlatformIconKind.Round, UnityEditor.Android.AndroidPlatformIconKind.Legacy })
                {
                    PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                    for (int i = 0; i < icons.Length; i++)
                    {
                        icons[i].SetTextures(kind == UnityEditor.Android.AndroidPlatformIconKind.Adaptive ? new[] { appIcon, appIcon } : new[] { appIcon });
                    }
                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
                }
            }

            BuildSettingsUtility.EnsureAllScenesInBuildSettings();
        }
    }
}
#endif
