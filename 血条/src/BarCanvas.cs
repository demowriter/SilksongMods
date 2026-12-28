using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace SilkHealthBars
{
    // One atlas and one graphic for all bars. Unchanged frames don't dirty the canvas.
    internal sealed class BarCanvas : Graphic
    {
        struct Quad
        {
            internal Rect Rect, UV;
            internal Color32 Tint;
        }
        readonly List<Quad> quads = new(32);
        readonly List<Text> labels = new(4);
        Texture2D atlas;
        Font font;
        int quadCount, textCount;
        float scale, xOffset, yOffset;
        bool changed;
        public override Texture mainTexture => atlas;

        internal static BarCanvas Create()
        {
            var root = new GameObject("SilkHealthBars HUD", typeof(RectTransform), typeof(Canvas));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var obj = new GameObject("Meters", typeof(RectTransform), typeof(CanvasRenderer));
            obj.transform.SetParent(root.transform, false);
            var layer = obj.AddComponent<BarCanvas>();
            layer.raycastTarget = false;
            var rect = layer.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.up;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            try
            {
                using var input = typeof(BarCanvas).Assembly.GetManifestResourceStream("bars.png");
                using var buffer = new MemoryStream();
                input.CopyTo(buffer);
                layer.atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    { name = "SilkHealthBars", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                if (!ImageConversion.LoadImage(layer.atlas, buffer.ToArray(), true) ||
                    layer.atlas.width != 2172 || layer.atlas.height != 868)
                    throw new InvalidDataException("Unexpected health bar atlas");
                layer.SetMaterialDirty();
                return layer;
            }
            catch { Destroy(root); throw; }
        }

        protected override void OnDestroy()
        {
            if (atlas) Destroy(atlas);
            base.OnDestroy();
        }

        internal void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        internal void Begin(Rect screen, float factor, Font face)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            scale = factor;
            xOffset = screen.xMin;
            yOffset = Screen.height - screen.yMax;
            font = face;
            quadCount = textCount = 0;
            changed = false;
        }

        internal void End()
        {
            if (quads.Count > quadCount)
            {
                quads.RemoveRange(quadCount, quads.Count - quadCount);
                changed = true;
            }
            for (int i = textCount; i < labels.Count; i++)
                if (labels[i].gameObject.activeSelf) labels[i].gameObject.SetActive(false);
            if (changed) SetVerticesDirty();
        }

        internal void Stamp(Rect source, float x, float y, float w, float h, float alpha,
                            uint rgb = 0xFFFFFF, float fraction = 1)
        {
            if (fraction <= 0 || alpha <= 0 || w <= 0 || h <= 0) return;
            var next = new Quad
            {
                Rect = new Rect(xOffset + x * scale, yOffset + y * scale, w * fraction * scale, h * scale),
                UV = new Rect(source.x / 1086, 1 - source.yMax / 434, source.width * fraction / 1086, source.height / 434),
                Tint = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(alpha * 255 + .5f))
            };
            if (quadCount == quads.Count) { quads.Add(next); changed = true; }
            else
            {
                Quad old = quads[quadCount];
                if (old.Rect != next.Rect || old.UV != next.UV || !old.Tint.Equals(next.Tint))
                {
                    quads[quadCount] = next;
                    changed = true;
                }
            }
            quadCount++;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var quad in quads)
            {
                int i = mesh.currentVertCount;
                var r = quad.Rect;
                var t = quad.UV;
                mesh.AddVert(new Vector3(r.xMin, -r.yMax), quad.Tint, new Vector2(t.xMin, t.yMin));
                mesh.AddVert(new Vector3(r.xMin, -r.yMin), quad.Tint, new Vector2(t.xMin, t.yMax));
                mesh.AddVert(new Vector3(r.xMax, -r.yMin), quad.Tint, new Vector2(t.xMax, t.yMax));
                mesh.AddVert(new Vector3(r.xMax, -r.yMax), quad.Tint, new Vector2(t.xMax, t.yMin));
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }
        }

        internal void Caption(string value, float left, float center, float width, float size, TextAnchor align,
                              float alpha, uint rgb)
        {
            if (!font) return;
            if (textCount == labels.Count)
            {
                var obj = new GameObject("Health label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                obj.transform.SetParent(transform, false);
                var label = obj.GetComponent<Text>();
                label.raycastTarget = label.supportRichText = false;
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.up;
                label.rectTransform.pivot = new Vector2(0, .5f);
                label.resizeTextForBestFit = true;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                var outline = obj.AddComponent<Outline>();
                outline.effectColor = new Color32(13, 8, 17, 235);
                outline.effectDistance = new Vector2(1.2f, -1.2f);
                labels.Add(label);
            }
            Text text = labels[textCount++];
            if (!text.gameObject.activeSelf) text.gameObject.SetActive(true);
            if (text.font != font) text.font = font;
            text.alignment = align;
            int px = Math.Max(8, Mathf.RoundToInt(size * scale));
            text.fontSize = text.resizeTextMaxSize = px;
            text.resizeTextMinSize = Math.Max(6, px * 2 / 3);
            text.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(alpha * 255 + .5f));
            text.rectTransform.sizeDelta = new Vector2(width * scale, px * 1.48f);
            text.rectTransform.anchoredPosition = new Vector2(xOffset + left * scale, -yOffset - center * scale);
            text.text = value;
        }
    }
}
