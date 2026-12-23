using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Automatic screenshots for the build server: started with "-fe-shots <folder>", otherwise inactive.
    public sealed partial class FiberEmpireBootstrap
    {
        // A virtual display never gives the window focus, so the player must not pause without it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void KeepRunningForShots()
        {
            if (ShotFolder() == null) return;
            Application.runInBackground = true;
            Debug.Log("Fiber Empire: screenshot run");
        }

        private static string ShotFolder()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-fe-shots") return args[i + 1];
            return null;
        }

        private IEnumerator TakeShots(string folder)
        {
            Directory.CreateDirectory(folder);
            yield return new WaitForSeconds(2f);
            yield return Shot(folder, "00_menu");
            StartGame(true);
            yield return Shot(folder, "01_start");

            var spots = new (string name, Vector3 at, float turn, float tilt)[]
            {
                ("02_ulica_polnoc", new Vector3(2f, .1f, -18f), 0f, 6f),
                ("03_ulica_slupy", new Vector3(-3f, .1f, 24f), 12f, 4f),
                ("04_podworko", new Vector3(4f, .1f, 3f), -70f, 8f),
                ("05_siedziba", new Vector3(-8f, .1f, 146f), -90f, 6f),
                ("06_osiedle", new Vector3(3f, .1f, 207f), 28f, 0f),
                ("07_wies", new Vector3(2f, .1f, 318f), 0f, 4f),
                ("08_klatka", LobbyExit, 90f, 8f),
                ("09_piwnica", BasementExit, 90f, 8f)
            };
            foreach (var spot in spots)
            {
                MovePlayer(spot.at, spot.turn);
                pitch = spot.tilt;
                yield return Shot(folder, spot.name);
            }
            Application.Quit();
        }

        private IEnumerator Shot(string folder, string name)
        {
            // Grass tiles and the minimap fill in over a few frames.
            for (int i = 0; i < 40; i++) yield return null;
            noticeUntil = 0f;
            yield return null;
            yield return new WaitForEndOfFrame();
            var picture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), picture.EncodeToJPG(88));
            Destroy(picture);
            Debug.Log("Fiber Empire shot: " + name);
        }
    }
}
