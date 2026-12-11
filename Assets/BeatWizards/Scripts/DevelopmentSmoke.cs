using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace BeatWizards
{
    // Explicit command-line opt-in for a local development-player smoke run. Never used in normal play.
    public sealed class DevelopmentSmoke : MonoBehaviour
    {
        public GameFlow flow;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-bw-smoke");
            if (index < 0 || index + 1 >= args.Length) yield break;
            string folder = Path.GetFullPath(args[index + 1]); Directory.CreateDirectory(folder);
            Application.runInBackground = true;
            Screen.SetResolution(1600, 900, false);
            while (flow.profile == null) yield return null;
            flow.SetSaveFolderForTests(Path.Combine(folder, "IsolatedSmokeSave"));
            yield return new WaitForSecondsRealtime(1);
            yield return Capture(folder, "01-menu");
            flow.NewRun("pyromancer", 0, true);
            yield return new WaitForSecondsRealtime(1);
            yield return Capture(folder, "02-city-shop");
            flow.StartNextWave();
            while (!flow.InputReady) yield return null;
            yield return new WaitForSecondsRealtime(2);
            flow.caster.SelectElement(0); flow.caster.SelectCategory(0);
            Vector2 point = new Vector2(14, flow.config.field.groundY);
            foreach (Enemy actor in flow.waves.Actors) if (actor.Alive) { point = actor.Position; break; }
            bool cast = flow.caster.TryCast(point, AudioSettings.dspTime);
            yield return new WaitForSecondsRealtime(.8f);
            yield return Capture(folder, "03-combat");
            flow.PauseToggle(); yield return new WaitForSecondsRealtime(.3f);
            yield return Capture(folder, "04-pause");
            flow.PauseToggle();
            EnemyData stressEnemy = Instantiate(flow.config.enemies[0]); stressEnemy.speed = 0; stressEnemy.attackDamage = 0;
            for (int i = 0; i < 250; i++)
            { Enemy actor = flow.waves.Spawn(stressEnemy, flow.config.field.groundY + (i % 5) * .5f); actor.transform.position = new Vector3(3 + (i % 30) * .45f, actor.Position.y, 0); }
            double elapsed = 0, maximumFrame = 0; int frames = 0;
            while (elapsed < 3) { yield return null; double frame = Time.unscaledDeltaTime; elapsed += frame; maximumFrame = Math.Max(maximumFrame, frame); frames++; }
            yield return Capture(folder, "05-crowded");
            File.WriteAllText(Path.Combine(folder, "player-smoke.txt"), $"Scene booted from menu. Cast accepted: {cast}. Living actors: {flow.waves.Living}.\nHidden-window update sample: {frames} updates in {elapsed:F3}s; average {elapsed / frames * 1000:F2}ms; maximum {maximumFrame * 1000:F2}ms.\nWindows skips hidden-window rendering: these timings are NOT rendered FPS. Captures use an explicit render target with the same scene and Canvas. Synthetic stationary crowd, not mobile or combat worst-case performance.\n");
            flow.ReturnToMenu(); Destroy(stressEnemy); Application.Quit(cast ? 0 : 1);
        }
        private IEnumerator Capture(string folder, string name)
        {
            Canvas canvas = flow.ui.safeArea.GetComponentInParent<Canvas>();
            RenderMode mode = canvas.renderMode; Camera previousCamera = canvas.worldCamera;
            int previousOrder = canvas.sortingOrder; canvas.sortingOrder = 1000;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = flow.gameCamera; canvas.planeDistance = 1;
            RenderTexture target = new RenderTexture(1600, 900, 24);
            RenderTexture previousTarget = flow.gameCamera.targetTexture; RenderTexture previousActive = RenderTexture.active;
            flow.gameCamera.targetTexture = target;
            yield return null; Canvas.ForceUpdateCanvases(); flow.gameCamera.Render(); RenderTexture.active = target;
            Texture2D image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            flow.gameCamera.targetTexture = previousTarget; RenderTexture.active = previousActive;
            canvas.renderMode = mode; canvas.worldCamera = previousCamera; canvas.sortingOrder = previousOrder; target.Release(); Destroy(target); Destroy(image);
        }
#endif
    }
}
