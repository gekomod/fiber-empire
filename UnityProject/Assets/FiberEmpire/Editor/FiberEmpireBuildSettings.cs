#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace FiberEmpire.Editor
{
    public sealed class FiberEmpireBuildSettings : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;
        public void OnPreprocessBuild(BuildReport report)
        {
            PlayerSettings.productName = "Fiber Empire";
            PlayerSettings.companyName = "FiberNet";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gekomod.fiberempire");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            if (EditorBuildSettings.scenes.Length == 0)
                throw new BuildFailedException("Fiber Empire has no enabled startup scene in Build Settings.");
            bool found = false;
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled && scene.path == "Assets/FiberEmpire/Scenes/Main.unity") found = true;
            if (!found) throw new BuildFailedException("Main.unity is not enabled in Build Settings.");
            Debug.Log("Fiber Empire identity configured: com.gekomod.fiberempire");
        }
    }
}
#endif
