using UnityEngine;
using UnityEngine.XR;
#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using MixedReality.Toolkit.Input.Simulation;
#endif

namespace HoloLimb.MagicPiano
{
    // Reuse the scene's existing MRTK camera. Simulator overrides are local to the
    // desktop scene instance and disappear on unload. UWP always uses tracked poses.
    public sealed class PianoView
    {
        public readonly Camera Camera;
        public readonly bool Desktop;
        readonly bool menu;
        Transform desk, instrument;
        RectTransform guide;
        public bool Ready
        {
            get
            {
                if (Desktop) return true;
                var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                if (head.isValid && head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked))
                    return tracked;
                // Some OpenXR runtimes expose tracking only through the Input System.
                var hmd = UnityEngine.InputSystem.InputSystem.GetDevice<UnityEngine.InputSystem.XR.XRHMD>();
                return hmd != null && hmd.isTracked.isPressed;
            }
        }

        public PianoView(PianoArt art, Transform parent, bool menu)
        {
            this.menu = menu;
            Camera = Camera.main;
#if UNITY_EDITOR || UNITY_STANDALONE
            Desktop = !XRSettings.isDeviceActive;
            if (Desktop)
            {
                var simulator = Object.FindObjectOfType<InputSimulator>();
                if (simulator) simulator.gameObject.SetActive(false);
                var driver = Camera.GetComponent<TrackedPoseDriver>();
                if (driver) driver.enabled = false;
                Camera.clearFlags = CameraClearFlags.SolidColor;
                Camera.backgroundColor = PianoArt.Hex(0x101C31);
                Camera.nearClipPlane = .015f;
                desk = art.Slab(parent, "Desktop work surface", Vector3.down * .003f,
                    new Vector3(4, .005f, 4), .01f, Color.white, true).transform;
                if (menu) art.Tint(desk.GetComponent<Renderer>(), Color.white, true, true);
                FrameDesktop();
            }
#endif
        }

        public void Locate(PianoArt art, Transform instrument, Transform panel)
        {
            if (Desktop)
            {
                this.instrument = instrument;
                desk.SetParent(instrument, false);
                return;
            }
            // The tabletop may start below the display. Remove this hint as soon as
            // the player finds the world-locked control panel.
            guide = PianoArt.CanvasAt(Camera.transform, "Find the piano", new Vector3(0, -.055f, .85f), 0, 266, 39);
            var background = art.Graphic<UnityEngine.UI.Image>(guide);
            art.RoundRect(background, 9);
            PianoArt.Size(background, 0, 0, 266, 39);
            background.color = PianoArt.Ink;
            var hint = art.Graphic<UnityEngine.UI.Text>(guide);
            PianoArt.Size(hint, 0, 0, 258, 37);
            hint.text = "Look down at the table";
            hint.fontSize = 68;
            hint.color = PianoArt.Mint;
            CheckGuide(panel);
        }

        void CheckGuide(Transform panel)
        {
            if (!guide) return;
            Vector3 direction = panel.position - Camera.transform.position;
            if (Vector3.Angle(Camera.transform.forward, direction) < 14)
            {
                Object.Destroy(guide.gameObject);
                guide = null;
            }
        }

        void FrameDesktop()
        {
            if (!Desktop) return;
            Vector3 eye = new Vector3(0, .52f, -.36f);
            Camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(0, .05f, .055f) - eye));
            float height = menu ? .137f : .158f;
            float width = menu ? .23f : .217f;
            float slope = Mathf.Max(height, width / Camera.aspect) / .62f;
            if (instrument)
            {
                // Fit the four front and rear extremes, even after a manual move or turn.
                for (int i = -1; i <= 1; i += 2)
                {
                    slope = Fit(slope, instrument.TransformPoint(.175f * i, 0, -.078f));
                    slope = Fit(slope, instrument.TransformPoint(.175f * i, .127f, .187f));
                    slope = Fit(slope, instrument.TransformPoint(.175f * i, .025f, .087f));
                }
            }
            Camera.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(slope);
        }

        float Fit(float slope, Vector3 world)
        {
            Vector3 local = Camera.transform.InverseTransformPoint(world);
            float extent = Mathf.Max(Mathf.Abs(local.y), Mathf.Abs(local.x) / Camera.aspect);
            return Mathf.Max(slope, 1.075f * extent / local.z);
        }

        public Choice Pointer(PianoPanel panel, out Ray ray, out bool clicked, out bool overPanel)
        {
            FrameDesktop();
            CheckGuide(panel.Root);
            clicked = false;
            ray = new Ray(Camera.transform.position, Camera.transform.forward);
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Desktop && Mouse.current != null)
            {
                ray = Camera.ScreenPointToRay(Mouse.current.position.ReadValue());
                clicked = Mouse.current.leftButton.wasPressedThisFrame;
            }
#endif
            return panel.Point(ray, Desktop, clicked, Time.unscaledDeltaTime, out overPanel);
        }

        public int KeyDown()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            var k = Keyboard.current;
            if (Desktop && k != null)
            {
                if (k.aKey.wasPressedThisFrame) return 0;
                if (k.sKey.wasPressedThisFrame) return 1;
                if (k.dKey.wasPressedThisFrame) return 2;
                if (k.fKey.wasPressedThisFrame) return 3;
                if (k.gKey.wasPressedThisFrame) return 4;
                if (k.hKey.wasPressedThisFrame) return 5;
                if (k.jKey.wasPressedThisFrame) return 6;
            }
#endif
            return -1;
        }

        public Choice Shortcut(Choice enter, Choice escape, bool allowRestart)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            var k = Keyboard.current;
            if (Desktop && k != null)
            {
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) return enter;
                if (k.escapeKey.wasPressedThisFrame) return escape;
                if (allowRestart && k.rKey.wasPressedThisFrame) return Choice.Restart;
                if (!menu && k.mKey.wasPressedThisFrame) return Choice.Sound;
            }
#endif
            return Choice.None;
        }
    }
}
