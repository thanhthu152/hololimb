using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using static HoloLimb.MagicPiano.Editor.PianoChecks;
using Stage = HoloLimb.MagicPiano.MagicPianoGame.Screen;
using Object = UnityEngine.Object;

namespace HoloLimb.MagicPiano.Editor
{
    // Batch-only smoke test. Sends real Input System events across frame boundaries.
    [InitializeOnLoad]
    public static class PianoPlayChecks
    {
        const string Flag = "HoloLimb.PianoChecks";
        const string Output = "Library/MagicPianoChecks";
        static IEnumerator routine;
        static int frame;
        static double started;
        static Keyboard keys;
        static Mouse mouse;

        static PianoPlayChecks()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Flag, false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode)
                {
                    started = EditorApplication.timeSinceStartup;
                    routine = Test();
                    EditorApplication.update += Step;
                }
            };
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run in batch mode only.");
            PianoChecks.Run();
            Directory.CreateDirectory(Output);
            EditorSceneManager.OpenScene("Assets/_Shared/Scenes/MainMenu.unity");
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        static void Step()
        {
            try
            {
                Check(EditorApplication.timeSinceStartup - started < 65, "Play Mode timeout");
                if (Time.frameCount == frame) return;
                frame = Time.frameCount;
                if (routine.MoveNext()) return;
                Debug.Log("Magic Piano Play Mode checks passed.");
                Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Exit(1);
            }
        }

        static void Exit(int code)
        {
            SessionState.EraseBool(Flag);
            EditorApplication.update -= Step;
            if (keys != null) InputSystem.RemoveDevice(keys);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            EditorApplication.Exit(code);
        }

        static void Capture(string name)
        {
            var cam = Camera.main;
            var target = RenderTexture.GetTemporary(1280, 800, 24);
            var active = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var old = cam.targetTexture;
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), image.EncodeToPNG());
            cam.targetTexture = old;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
        }

        static IEnumerable Tap(Key key, int held = 2)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(key));
            for (int i = 0; i < held; i++) yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
            yield return null;
        }

        static IEnumerable Click(Vector3 world)
        {
            var pos = Camera.main.WorldToScreenPoint(world);
            var state = new MouseState { position = pos };
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pos });
            yield return null;
            yield return null;
        }

        static Vector3 Button(float x, float y)
        {
            return GameObject.Find("Control panel").transform.TransformPoint(new Vector3(x * 4, y * 4, 0));
        }

        static void CheckRig()
        {
            Check(Object.FindObjectsOfType<Camera>().Length == 1, "one camera");
            Check(Object.FindObjectsOfType<AudioListener>().Length == 1, "one listener");
            Check(Object.FindObjectsOfType<UnityEngine.EventSystems.EventSystem>().Length <= 1, "no duplicate EventSystem");
            foreach (var t in Object.FindObjectsOfType<Transform>())
                Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "missing script on " + t.name);
        }

        static void CheckDwell()
        {
            var art = new PianoArt(AssetDatabase.LoadAssetAtPath<Font>(
                "Packages/org.mixedrealitytoolkit.standardassets/Fonts/Selawik-Semibold-MRTKIcons.ttf"),
                Shader.Find("HoloLimb/Piano Finish"));
            var panel = new PianoPanel(art, null, Vector3.up * 10, 0);
            panel.Begin();
            panel.Button(Choice.Lock, "Lock position", 0, 0, 80);
            panel.End();
            var ray = new Ray(Vector3.up * 10 - Vector3.forward, Vector3.forward);
            int triggers = 0;
            for (int i = 0; i < 80; i++)
            {
                if (panel.Point(ray, false, false, .05f, out _) == Choice.Lock) triggers++;
                if (i < 23) Check(triggers == 0, "dwell threshold");
            }
            Check(triggers == 1, "continuous dwell fires once");
            panel.Point(new Ray(Vector3.zero, Vector3.forward), false, false, .05f, out _);
            for (int i = 0; i < 30; i++)
                if (panel.Point(ray, false, false, .05f, out _) == Choice.Lock) triggers++;
            Check(triggers == 2, "look away to re-arm");
            Object.Destroy(panel.Root.gameObject);
            art.Dispose();
        }

        static IEnumerator Test()
        {
            for (int i = 0; i < 10; i++) yield return null;
            // The batch Editor has no focused Game view. Use an in-memory copy in this test process.
            Application.runInBackground = true;
            var settings = Object.Instantiate(InputSystem.settings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            keys = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            CheckRig();
            CheckDwell();
            yield return null;
            Capture("01-menu");
            foreach (var step in Click(Button(54, -33))) yield return step;
            for (int i = 0; i < 12; i++) yield return null;
            var game = Object.FindObjectOfType<MagicPianoGame>();
            Check(game && game.State == Stage.Place && game.Instrument, "menu click opens instrument");
            CheckRig();
            foreach (var renderer in game.GetComponentsInChildren<MeshRenderer>())
                Check(renderer.sharedMaterial && renderer.sharedMaterial.shader.isSupported, "material " + renderer.name);
            Capture("02-placement");
            foreach (var step in Click(Button(-84, -44))) yield return step;
            Check(game.State == Stage.Adjust, "manual placement");
            Capture("03-adjust");
            foreach (var step in Click(Button(41, -15))) yield return step;
            Check(Quaternion.Angle(game.Instrument.rotation, Quaternion.identity) > 4, "manual yaw");
            for (int i = 0; i < 5; i++)
            {
                foreach (var step in Click(Button(41, -15))) yield return step;
                foreach (var step in Click(Button(-40, -15))) yield return step;
            }
            Check(game.Instrument.position.y < -.02f, "vertical move");
            foreach (var corner in new[] { Button(-175, 71), Button(175, 71), Button(-175,-71), Button(175,-71) })
            {
                Vector3 v = Camera.main.WorldToViewportPoint(corner);
                Check(v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1, "adjust controls stay in view");
            }
            Capture("03-turned");
            foreach (var step in Click(Button(-121, -50))) yield return step;
            Check(game.Instrument.position == Vector3.zero, "placement reset");
            foreach (var step in Tap(Key.Enter)) yield return step;
            Check(game.State == Stage.Ready, "position lock");
            Capture("04-ready");
            foreach (var step in Tap(Key.Enter)) yield return step;
            Check(game.State == Stage.Playing && game.Session.Count == 5, "guided start");
            Capture("05-guided");
            int original = game.Session.Target;
            foreach (var step in Tap(Key.D, 10)) yield return step;
            Check(game.Session.Target == original && game.Session.Incorrect == 1, "incorrect held key");
            Capture("06-retry");
            foreach (var step in Tap(Key.Escape)) yield return step;
            Check(game.State == Stage.Rest && game.Session.Paused, "pause");
            Capture("07-pause");
            foreach (var step in Tap(Key.Enter)) yield return step;
            Check(!game.Session.Paused, "resume");
            var bindings = new[] { Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J };
            for (int i = 0; i < 5; i++)
            {
                foreach (var step in Tap(bindings[game.Session.Target])) yield return step;
                Check(game.Session.Correct == i + 1, "guided note " + i);
                if (i == 0) Capture("08-success");
                while (game.Session.Revealing || (game.Session.Complete && game.State == Stage.Playing)) yield return null;
                if (i == 2) Capture("09-progress");
            }
            Check(game.State == Stage.Results && Math.Abs(game.Session.Accuracy - 83.3333) < .001, "results");
            Capture("10-results");
            foreach (var step in Click(Button(109, -43))) yield return step;
            Check(game.State == Stage.Playing && game.Session.Incorrect == 0 && game.Session.Correct == 0, "replay");
            foreach (var step in Tap(Key.Escape)) yield return step;
            foreach (var step in Click(Button(0, -40))) yield return step;
            foreach (var step in Click(Button(109, 4))) yield return step;
            Check(game.Difficulty == 2, "choose hard");
            foreach (var step in Click(Button(9, -40))) yield return step;
            Check(game.State == Stage.Fingers, "hand selection");
            Capture("12-hands");
            foreach (var step in Click(Button(99, -43))) yield return step;
            Check(game.Session.RequestedTip == 7 && game.Session.Count == 15, "finger cue");
            Capture("13-fingers");
            foreach (var step in Tap(Key.F)) yield return step;
            Check(game.Session.Correct == 1, "desktop finger exercise");
            foreach (var step in Tap(Key.Escape)) yield return step;
            foreach (var step in Click(Button(0, -40))) yield return step;
            foreach (var step in Click(Button(-64, -40))) yield return step;
            Check(game.Session.Free, "free play");
            for (int i = 0; i < 7; i++)
            {
                var point = game.Instrument.TransformPoint(PianoKeyboard.Centre(i), PianoKeyboard.Surface, -.01f);
                foreach (var step in Click(point)) yield return step;
                Check(game.Session.Correct == i + 1, "mouse note " + i);
                var voice = Array.Find(game.GetComponents<AudioSource>(), v => v.isPlaying && v.clip && v.clip.name == PianoSession.Notes[i] + "4");
                Check(voice, "AudioSource playing note " + i);
                CheckPitch(voice.clip, PianoAudio.Hertz[i]);
            }
            Capture("11-free");
            foreach (var step in Tap(Key.M)) yield return step;
            Check(!game.sound, "mute");
            foreach (var voice in game.GetComponents<AudioSource>()) Check(!voice.isPlaying, "voices muted");
            foreach (var key in bindings)
                foreach (var step in Tap(key)) yield return step;
            Check(game.Session.Correct == 14, "all seven keyboard shortcuts");
            foreach (var step in Tap(Key.R)) yield return step;
            Check(game.Session.Correct == 0 && game.Session.Free, "restart shortcut");
            foreach (var step in Tap(Key.Enter)) yield return step;
            Check(game.State == Stage.Results, "end free play");
            foreach (var step in Click(Button(-109, -43))) yield return step;
            for (int i = 0; i < 12; i++) yield return null;
            Check(SceneManager.GetActiveScene().name == "MainMenu" && Object.FindObjectOfType<PianoLauncher>(), "return to menu");
            CheckRig();
        }

        static void CheckPitch(AudioClip clip, float hz)
        {
            var pcm = new float[clip.samples];
            Check(clip.GetData(pcm, 0), "PCM readable");
            double re = 0, im = 0;
            for (int i = 0; i < pcm.Length; i++)
            {
                Check(Math.Abs(pcm[i]) < 1, "PCM headroom");
                double phase = 2 * Math.PI * hz * i / clip.frequency;
                re += pcm[i] * Math.Cos(phase);
                im += pcm[i] * Math.Sin(phase);
            }
            Check(Math.Sqrt(re*re + im*im) > .035 * pcm.Length, "fundamental " + hz);
        }
    }
}
