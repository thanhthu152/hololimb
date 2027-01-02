using UnityEngine;
using UnityEngine.SceneManagement;
using static HoloLimb.MagicPiano.PianoArt;

namespace HoloLimb.MagicPiano
{
    // A single, removable entry in the team's otherwise empty MainMenu scene.
    public sealed class PianoLauncher : MonoBehaviour
    {
        [SerializeField] Font font;
        [SerializeField] Shader finish;
        PianoArt art;
        PianoView view;
        PianoPanel panel;

        void Start()
        {
            art = new PianoArt(font, finish);
            view = new PianoView(art, transform, true);
        }

        void LateUpdate()
        {
            if (panel == null)
            {
                if (!view.Ready) return;
                var eye = view.Camera.transform;
                var pos = view.Desktop ? new Vector3(0, .05f, .055f) : eye.position + eye.forward * .9f;
                panel = new PianoPanel(art, transform, pos, 0, true);
                panel.Root.rotation = eye.rotation;
                panel.Begin();
                panel.Logo(-135, 44);
                panel.Label("HoloLimb", -72, 44, 80, 16, White, TextAnchor.MiddleLeft);
                panel.Label("Finger dexterity", 88, 44, 122, 12, Soft, TextAnchor.MiddleRight);
                panel.Box(0, 25, 300, .8f, .4f, Slate);
                for (int i = 0; i < 7; i++)
                {
                    panel.Box(-143 + i * 14, -17, 12.5f, 55, 2, i == 3 ? Mint : White);
                }
                for (int i = 0; i < 6; i++)
                    if (i != 2) panel.Box(-136 + i * 14, 1, 7, 23, 1, Ink);
                panel.Label("Magic Piano", 54, 2, 185, 23, White);
                panel.Button(Choice.Open, view.Desktop ? "Play Magic Piano" : "Look here to play", 54, -33, 176, true, 33, 14);
                panel.End();
            }
            if (view.Pointer(panel, out _, out _, out _) == Choice.Open ||
                view.Shortcut(Choice.Open, Choice.None, false) == Choice.Open)
            {
                enabled = false;
                SceneManager.LoadScene("MagicPiano");
            }
        }

        void OnDestroy() => art?.Dispose();
    }
}
