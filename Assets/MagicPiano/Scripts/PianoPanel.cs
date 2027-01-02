using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static HoloLimb.MagicPiano.PianoArt;

namespace HoloLimb.MagicPiano
{
    public enum Choice
    {
        None, Open, Menu, Sound, Place, Adjust, Lock, Centre, Scan, Sample,
        Left, Right, Up, Down, Nearer, Farther, TurnLeft, TurnRight,
        Easy, Medium, Hard, Start, Free, Fingers, LeftHand, RightHand, Pause, Resume, Restart, Setup, Finish
    }

    // One world-space canvas. Reuse its graphics when the exercise changes state.
    public sealed class PianoPanel
    {
        readonly PianoArt art;
        public readonly RectTransform Root;
        readonly List<Image> images = new List<Image>();
        readonly List<Text> labels = new List<Text>();
        readonly List<ButtonArea> buttons = new List<ButtonArea>();
        readonly Image dwell, cursor;
        int imageIndex, labelIndex;
        Choice focused, consumed;
        float elapsed;

        struct ButtonArea
        {
            public Choice action;
            public Rect bounds;
            public Image face;
            public Color color;
        }

        public PianoPanel(PianoArt art, Transform parent, Vector3 position, float angle, bool menu = false)
        {
            this.art = art;
            Root = CanvasAt(parent, "Control panel", position, angle, 350, 142);
            dwell = art.Graphic<Image>(Root);
            art.RoundRect(dwell, 1.5f);
            dwell.enabled = false;
            cursor = art.Graphic<Image>(Root);
            art.RoundRect(cursor, 1.8f);
            cursor.enabled = false;
            if (menu) Root.localScale *= 1.08f;
        }

        public void Begin()
        {
            buttons.Clear();
            imageIndex = labelIndex = 0;
            Box(0, 0, 350, 142, 15, Hex(0x56879F));
            Box(0, 0, 348, 140, 14, Hex(0x102039));
        }

        public void End()
        {
            for (int i = imageIndex; i < images.Count; i++) images[i].enabled = false;
            for (int i = labelIndex; i < labels.Count; i++) labels[i].enabled = false;
            dwell.transform.SetAsLastSibling();
            cursor.transform.SetAsLastSibling();
        }

        public void Header(bool sound, Choice right, string caption)
        {
            Logo(-149, 49);
            Label("Magic Piano", -77, 49, 104, 16, White, TextAnchor.MiddleLeft);
            Button(Choice.Sound, sound ? "Sound on" : "Sound off", 57, 49, 72, false, 25, 11);
            Button(right, caption, 132, 49, 60, false, 25, 11);
            Box(0, 29, 318, .8f, .4f, Slate);
        }

        public void Logo(float x, float y)
        {
            for (int i = 0; i < 5; i++)
            {
                float height = i == 1 ? 21 : i == 3 ? 17 : i == 2 ? 12 : 7;
                Box(x + (i - 2) * 5.3f, y, 3.2f, height, 1.6f, Mint);
            }
        }

        public Image Box(float x, float y, float w, float h, float radius, Color colour)
        {
            if (imageIndex == images.Count) images.Add(art.Graphic<Image>(Root));
            var image = images[imageIndex++];
            image.enabled = true;
            Size(image, x, y, w, h);
            art.RoundRect(image, radius);
            image.color = colour;
            image.transform.SetAsLastSibling();
            return image;
        }

        public void Label(string value, float x, float y, float width, float size, Color colour,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            if (labelIndex == labels.Count) labels.Add(art.Graphic<Text>(Root));
            var label = labels[labelIndex++];
            label.enabled = true;
            label.text = value;
            label.fontSize = Mathf.RoundToInt(size * 4);
            label.alignment = align;
            label.color = colour;
            Size(label, x, y, width, size * 1.5f);
            label.transform.SetAsLastSibling();
        }

        public void Button(Choice action, string caption, float x, float y, float width, bool primary = false,
            float height = 30, float size = 13)
        {
            Color fill = primary ? Mint : Slate;
            var face = Box(x, y, width, height, 7, fill);
            Label(caption, x, y, width, size, primary ? Ink : White);
            buttons.Add(new ButtonArea
            {
                bounds = new Rect(x - width / 2, y - height / 2, width, height),
                action = action, face = face, color = fill
            });
        }

        // Head direction is used for controls only. It never plays a note. Dwell locks
        // until the player looks away, even if a different button appears underneath.
        public Choice Point(Ray ray, bool desktop, bool click, float dt, out bool overPanel)
        {
            Vector2 point = default;
            var plane = new Plane(Root.forward, Root.position);
            overPanel = plane.Raycast(ray, out float distance);
            if (overPanel)
            {
                point = Root.InverseTransformPoint(ray.GetPoint(distance)) * .25f;
                overPanel = Mathf.Abs(point.x) <= 175 && Mathf.Abs(point.y) <= 71;
            }
            ButtonArea selected = default;
            foreach (var b in buttons)
            {
                bool hovered = overPanel && b.bounds.Contains(point);
                if (hovered) selected = b;
                Color desired = hovered ? Color.Lerp(b.color, Color.white, .22f) : b.color;
                if (b.face.color != desired) b.face.color = desired;
            }
            if (desktop) return click ? selected.action : Choice.None;
            cursor.enabled = overPanel;
            if (overPanel)
            {
                Size(cursor, point.x, point.y, 3.6f, 3.6f);
                cursor.color = selected.color == Mint ? Ink : White;
            }
            dwell.enabled = selected.action != Choice.None && consumed == Choice.None;
            if (focused != selected.action)
            {
                elapsed = 0;
                focused = selected.action;
            }
            if (focused == Choice.None || !overPanel)
            {
                consumed = Choice.None;
                return Choice.None;
            }
            if (consumed != Choice.None) return Choice.None;
            elapsed += Mathf.Min(.06f, dt);
            float threshold = focused == Choice.Menu || focused == Choice.Restart ? 1.8f : 1.25f;
            float w = (selected.bounds.width - 8) * Mathf.Clamp01(elapsed / threshold);
            Size(dwell, selected.bounds.xMin + 4 + w / 2, selected.bounds.yMin + 3, w, 2.5f);
            dwell.color = selected.color == Mint ? Ink : Mint;
            if (elapsed < threshold) return Choice.None;
            consumed = focused;
            return focused;
        }
    }
}
