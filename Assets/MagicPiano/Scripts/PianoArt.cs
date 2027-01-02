using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HoloLimb.MagicPiano
{
    // One session owns its generated assets. Reuse each shape for all matching keys.
    public sealed class PianoArt
    {
        public readonly Font Font;
        public readonly Sprite Round;
        readonly Material finish;
        readonly Dictionary<Vector4, Mesh> meshes = new Dictionary<Vector4, Mesh>();
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int DeskId = Shader.PropertyToID("_Desk");

        public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static readonly Color Ink = Hex(0x10243B), White = Hex(0xF5FAFF),
            Mint = Hex(0x52E7D6), Soft = Hex(0xB6CEDE), Slate = Hex(0x26415E),
            Green = Hex(0x88EEB8), Peach = Hex(0xFFCE94);

        public PianoArt(Font font, Shader shader)
        {
            Font = font;
            finish = new Material(shader) { name = "Piano • satin" };
            var mask = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[4096];
            for (int i = 0; i < pixels.Length; i++)
            {
                float r = new Vector2(i % 64 - 31.5f, i / 64 - 31.5f).magnitude;
                pixels[i] = new Color(1, 1, 1, Mathf.Clamp01(32 - r));
            }
            mask.SetPixels32(pixels);
            mask.Apply(false, true);
            Round = Sprite.Create(mask, new Rect(0, 0, 64, 64), Vector2.one * .5f, 100,
                0, SpriteMeshType.FullRect, new Vector4(31, 31, 31, 31));
        }

        public static Transform Child(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        public MeshRenderer Slab(Transform parent, string name, Vector3 centre, Vector3 size,
            float radius, Color color, bool desktop = false)
        {
            var shape = new Vector4(size.x, size.y, size.z, radius);
            if (!meshes.TryGetValue(shape, out var mesh))
            {
                mesh = RoundedBlock(size, radius);
                meshes.Add(shape, mesh);
            }
            var part = Child(parent, name, centre).gameObject;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Tint(renderer, color, desktop);
            return renderer;
        }

        public void Tint(Renderer renderer, Color color, bool desktop = false, bool menu = false)
        {
            properties.SetColor(ColorId, color);
            properties.SetFloat(DeskId, menu ? 2 : desktop ? 1 : 0);
            renderer.SetPropertyBlock(properties);
        }

        static Mesh RoundedBlock(Vector3 size, float radius)
        {
            const int segments = 6, ring = 4 * (segments + 1);
            Vector3 half = size * .5f;
            float bevel = Mathf.Min(.0016f, radius * .55f, size.y * .24f);
            var vertices = new Vector3[ring * 5 + 2];
            var colors = new Color[vertices.Length];
            var indices = new List<int>(ring * 30);
            for (int i = 0; i < ring; i++)
            {
                int corner = i / (segments + 1);
                float a = (corner + (i % (segments + 1)) / (float)segments) * Mathf.PI * .5f;
                Vector3 n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var origin = new Vector3((corner == 0 || corner == 3 ? 1 : -1) * (half.x - radius),
                    0, (corner < 2 ? 1 : -1) * (half.z - radius));
                float light = .5f - .28f * n.x - .21f * n.z;
                for (int layer = 0; layer < 5; layer++)
                {
                    float inset = layer == 0 || layer == 4 ? bevel : layer == 3 ? bevel * .27f : 0;
                    float y = layer == 0 ? -half.y : layer == 1 ? -half.y + bevel :
                        layer == 2 ? half.y - bevel : layer == 3 ? half.y - bevel * .27f : half.y;
                    int at = layer * ring + i;
                    vertices[at] = origin + n * (radius - inset) + Vector3.up * y;
                    float brightness = layer == 0 ? .22f : layer == 1 ? .29f + light * .18f :
                        layer == 2 ? .4f + light * .3f : layer == 3 ? .68f + light * .29f : 1 - .075f * vertices[at].z / half.z;
                    colors[at] = new Color(brightness, layer == 3 ? .058f * light : 0, 0);
                    if (layer == 4) continue;
                    int b = layer * ring + (i + 1) % ring;
                    indices.Add(at); indices.Add(at + ring); indices.Add(b);
                    indices.Add(b); indices.Add(at + ring); indices.Add(b + ring);
                }
                int j = (i + 1) % ring;
                indices.Add(5 * ring); indices.Add(i); indices.Add(j);
                indices.Add(5 * ring + 1); indices.Add(4 * ring + j); indices.Add(4 * ring + i);
            }
            vertices[ring * 5] = Vector3.down * half.y;
            vertices[ring * 5 + 1] = Vector3.up * half.y;
            colors[ring * 5] = colors[ring * 5 + 1] = Color.red;
            var mesh = new Mesh { name = "Piano • rounded block", vertices = vertices, colors = colors };
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        // A millimetre is four canvas units, giving crisp text without TMP Essentials.
        public static RectTransform CanvasAt(Transform parent, string name, Vector3 centre, float tilt,
            float width, float height, float scale = .00025f)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.localPosition = centre;
            rect.localRotation = Quaternion.Euler(tilt, 0, 0);
            rect.localScale = Vector3.one * scale;
            rect.sizeDelta = new Vector2(width, height) * 4;
            obj.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            return rect;
        }

        public static void Size(Graphic item, float x, float y, float w, float h)
        {
            item.rectTransform.anchoredPosition = new Vector2(x, y) * 4;
            item.rectTransform.sizeDelta = new Vector2(w, h) * 4;
        }

        public T Graphic<T>(Transform parent) where T : Graphic
        {
            var obj = new GameObject(typeof(T).Name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var g = obj.AddComponent<T>();
            g.raycastTarget = false;
            if (g is Text t)
            {
                t.font = Font;
                t.alignment = TextAnchor.MiddleCenter;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.alignByGeometry = true;
            }
            return g;
        }

        public void RoundRect(Image item, float radius)
        {
            item.sprite = Round;
            item.type = Image.Type.Sliced;
            item.pixelsPerUnitMultiplier = 31f / (radius * 4);
        }

        public void Dispose()
        {
            foreach (var mesh in meshes.Values) Object.Destroy(mesh);
            Object.Destroy(finish);
            Object.Destroy(Round.texture);
            Object.Destroy(Round);
        }
    }
}
