using UnityEngine;
using UnityEngine.UI;
using static HoloLimb.MagicPiano.PianoArt;

namespace HoloLimb.MagicPiano
{
    public sealed class PianoKeyboard
    {
        public const float Surface = .018f;
        const float Pitch = .044f, Length = .128f, Height = .011f;
        static readonly Color Ivory = Hex(0xFFF9E9), Inactive = Hex(0xBAC9D0), Target = Hex(0x34ECF1);
        readonly PianoArt art;
        readonly Transform root;
        readonly Key[] keys = new Key[7];

        sealed class Key
        {
            public MeshRenderer cap;
            public Color colour, flash;
            public Image marker;
            public double hitTime = -1;
        }

        public static float Centre(int i) => (i - 3) * Pitch;

        public static int KeyAt(Vector3 point, float margin)
        {
            if (Mathf.Abs(point.z) > Length * .5f) return -1;
            int index = Mathf.RoundToInt(point.x / Pitch) + 3;
            if (index < 0 || index > 6) return -1;
            float dx = Mathf.Abs(point.x - Centre(index));
            if (dx > Pitch * .5f - margin) return -1;
            if (point.z > .021f && dx > .012f)
            {
                int seam = point.x > Centre(index) ? index : index - 1;
                if (Accidental(seam)) return -1;
            }
            return index;
        }

        static bool Accidental(int seam) => seam == 0 || seam == 1 || seam == 3 || seam == 4 || seam == 5;

        public PianoKeyboard(PianoArt art, Transform parent, bool desktop)
        {
            this.art = art;
            root = parent;
            art.Slab(root, "Plinth", new Vector3(0, .004f, 0), new Vector3(.35f, .008f, .156f), .015f, Hex(0x172942));
            art.Slab(root, "Inlay", new Vector3(0, .008f, 0), new Vector3(.348f, .002f, .154f), .014f, Hex(0x55C6C9));
            art.Slab(root, "Case", new Vector3(0, .011f, 0), new Vector3(.349f, .005f, .155f), .014f, Hex(0x263E5C));
            art.Slab(root, "Key bed", new Vector3(0, .013f, 0), new Vector3(.314f, .002f, .136f), .008f, Hex(0x070E20));
            for (int i = 0; i < 7; i++)
            {
                var cap = art.Slab(root, PianoSession.Notes[i] + "4", new Vector3(Centre(i), Surface - Height * .5f, 0),
                    new Vector3(Pitch - .0025f, Height, Length), .0045f, Ivory);
                var label = CanvasAt(cap.transform, "Note", Vector3.up * (Height * .5f + .0004f), 90, 42, 128);
                var note = art.Graphic<Text>(label);
                Size(note, 0, desktop ? -12 : -20, 40, 30);
                note.text = PianoSession.Notes[i].ToString();
                note.fontSize = 83;
                note.color = Ink;
                if (desktop)
                {
                    var badge = art.Graphic<Image>(label);
                    Size(badge, 0, -43, 17, 16);
                    art.RoundRect(badge, 4);
                    badge.color = new Color(.06f,.15f,.25f,.12f);
                    var shortcut = art.Graphic<Text>(label);
                    Size(shortcut, 0, -43, 17, 16);
                    shortcut.text = PianoSession.Shortcuts[i].ToString();
                    shortcut.fontSize = 40;
                    shortcut.color = Hex(0x344D62);
                }
                var marker = art.Graphic<Image>(label);
                Size(marker, 0, 10, 15, 5);
                art.RoundRect(marker, 2.5f);
                marker.color = Ink;
                marker.enabled = false;
                keys[i] = new Key { cap = cap, marker = marker };
                if (Accidental(i))
                {
                    art.Slab(root, "Rear accent", new Vector3(Centre(i) + Pitch * .5f, Surface + .0045f, .043f),
                        new Vector3(.019f, .010f, .043f), .003f, Hex(0x15243A));
                }
            }
        }

        public int Pick(Ray ray)
        {
            var plane = new Plane(root.up, root.TransformPoint(Vector3.up * Surface));
            return plane.Raycast(ray, out float distance) ? KeyAt(root.InverseTransformPoint(ray.GetPoint(distance)), .001f) : -1;
        }

        public void Strike(int index, Color flash, double now)
        {
            keys[index].hitTime = now;
            keys[index].flash = flash;
        }

        public void Draw(PianoSession session, bool playing, int hover, double now, float delta)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                float age = (float)(now - key.hitTime);
                bool target = playing && session.Target == i;
                Color color = target ? Target : playing && !session.Active(i) ? Inactive : Ivory;
                if (hover == i && !target) color = Color.Lerp(color, Mint, .33f);
                if (age < .32f && !target) color = Color.Lerp(key.flash, color, Mathf.InverseLerp(.19f, .32f, age));
                if (key.colour != color)
                {
                    art.Tint(key.cap, color);
                    key.colour = color;
                }
                if (key.marker.enabled != target) key.marker.enabled = target;
                var t = key.cap.transform;
                Vector3 p = t.localPosition;
                float y = Surface - Height * .5f - (age < .115f ? .0036f : 0);
                if (p.y != y)
                {
                    p.y = Mathf.MoveTowards(p.y, y, delta * (p.y > y ? .065f : .03f));
                    t.localPosition = p;
                }
            }
        }
    }
}
