using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace FiberEmpire
{
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            var root = new GameObject("Fiber Empire Runtime");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<MainMenuController>();
        }
    }
}
