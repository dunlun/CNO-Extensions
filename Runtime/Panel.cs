using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // One batched mesh for lines, markers and fills. Positions are in page units,
    // measured from the upper left. Text objects are reused between updates.
    public sealed class Panel : MaskableGraphic
    {
        struct Quad
        {
            public Vector2 A, B, C, D;
            public Color32 Ink;
        }

        readonly List<Quad> quads = new List<Quad>(256);
        readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
        static readonly Vector2 Mid = new Vector2(.5f, .5f);
        TMP_FontAsset font;
        int used;
        public float W, H;
        public static readonly Color Green = new Color32(88, 237, 135, 255);
        public static readonly Color Dim = new Color32(118, 181, 148, 255);
        public static readonly Color Edge = new Color32(36, 99, 68, 255);
        public static readonly Color Curve = new Color32(45, 169, 103, 255);
        public static readonly Color Dark = new Color32(3, 9, 11, 255);

        public static Panel Create(Transform parent, TMP_FontAsset font, string title,
                                   Vector2 offset, Vector2 size, float width, float height)
        {
            RectTransform rt = G.At("CNOX_" + title, parent, Mid, offset, new Vector2(width, height));
            rt.localScale = new Vector3(size.x / width, size.y / height, 1f);
            Panel panel = rt.gameObject.AddComponent<Panel>();
            panel.font = font;
            panel.raycastTarget = false;
            panel.W = width;
            panel.H = height;
            return panel;
        }

        public void Begin()
        {
            quads.Clear();
            used = 0;
        }

        public void End()
        {
            for (int i = used; i < labels.Count; i++) labels[i].gameObject.SetActive(false);
            SetVerticesDirty();
        }

        Vector2 At(float x, float y) { return new Vector2(x - W * .5f, H * .5f - y); }

        public void Text(float x, float y, float width, float size, string value, Color ink,
                         TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            Vector2 pos = At(x + width * .5f, y);
            Vector2 box = new Vector2(width, size * 1.4f);
            if (used == labels.Count)
            {
                var label = G.Text("Label", transform, Mid, pos, box, "", size, ink, align, font);
                label.richText = false;
                labels.Add(label);
            }
            var t = labels[used++];
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            if (t.rectTransform.anchoredPosition != pos) t.rectTransform.anchoredPosition = pos;
            if (t.rectTransform.sizeDelta != box) t.rectTransform.sizeDelta = box;
            if (t.alignment != align) t.alignment = align;
            if (t.fontSize != size) t.fontSize = size;
            if (t.color != ink) t.color = ink;
            if (t.text != value) t.text = value;
        }

        public void Center(float x, float y, float width, float size, string value, Color ink)
        {
            Text(x - width * .5f, y, width, size, value, ink, TextAlignmentOptions.Center);
        }

        public void Fill(float x, float y, float width, float height, Color ink)
        {
            Band(x,x+width,y,x,x+width,y+height,ink);
        }

        public void Band(float left, float right, float top, float lowerLeft, float lowerRight, float bottom, Color ink)
        {
            quads.Add(new Quad { A=At(left,top), B=At(right,top), C=At(lowerRight,bottom), D=At(lowerLeft,bottom), Ink=ink });
        }

        public void Line(float x, float y, float u, float v, Color ink, float thickness = 1f)
        {
            Vector2 a = At(x, y), b = At(u, v);
            Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized * (.5f * thickness);
            quads.Add(new Quad { A=a+n, B=b+n, C=b-n, D=a-n, Ink=ink });
        }

        public void Arc(float cx, float cy, float r, float start, float end, Color ink, float thickness)
        {
            int steps = Mathf.CeilToInt(Mathf.Abs(end-start) / (r > 60 ? 2f : 12f));
            float x = 0, y = 0;
            for (int i=0; i<=steps; i++)
            {
                float a = Mathf.Lerp(start, end, (float)i / steps) * Mathf.Deg2Rad;
                float u = cx + r * Mathf.Cos(a), v = cy + r * Mathf.Sin(a);
                if (i > 0) Line(x, y, u, v, ink, thickness);
                x=u; y=v;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (Quad q in quads)
            {
                int n = vh.currentVertCount;
                vh.AddVert(q.A, q.Ink, Vector2.zero);
                vh.AddVert(q.B, q.Ink, Vector2.zero);
                vh.AddVert(q.C, q.Ink, Vector2.zero);
                vh.AddVert(q.D, q.Ink, Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
                vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
