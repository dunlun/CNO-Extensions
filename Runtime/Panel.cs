using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // One preset per HMD canvas, shared by steady and flashing emitter IDs.
    sealed class HmdText
    {
        Material edge;
        bool tried;
        public void Apply(Panel panel){
            var label=panel.LastLabel;
            if(!tried){
                tried=true;
                var source=label.font?label.font.material:null;
                if(!source || !source.HasProperty("_OutlineWidth") || !source.HasProperty("_OutlineColor"))return;
                edge=new Material(source);
                edge.SetFloat("_OutlineWidth",.14f);
                edge.SetColor("_OutlineColor",new Color32(6,15,20,210));
                edge.EnableKeyword("OUTLINE_ON");
            }
            if(edge && label.fontSharedMaterial!=edge)label.fontSharedMaterial=edge;
        }
        public void Clear(){
            if(edge)UnityEngine.Object.Destroy(edge);
            edge=null;tried=false;
        }
    }

    // One batched mesh for lines, markers and fills. Positions are in page units,
    // measured from the upper left. Text objects are reused between updates.
    public sealed class Panel : MaskableGraphic
    {
        struct Quad
        {
            public Vector2 A, B, C, D;
            public Color32 Ink;
            public byte Caps;
        }

        readonly List<Quad> quads = new List<Quad>(256);
        struct ArcRun {
            public int First,Count;
            public float X,Y,Radius,Start,End,Width;
            public Color Ink;
        }
        readonly List<ArcRun> arcs=new List<ArcRun>(8);
        int written,arcIndex;
        bool dirty,building;
        float strokePixel;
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

        public void Begin(float pixel=0)
        {
            if(strokePixel!=pixel){strokePixel=pixel;dirty=true;}
            // An interrupted frame may have overwritten part of a cached arc.
            if(building){arcs.Clear();dirty=true;}
            building=true;
            used=written=arcIndex=0;
        }

        // After Begin, keep the last completed mesh and refresh labels only.
        public void KeepGeometry(){
            written=quads.Count;
            arcIndex=arcs.Count;
        }

        public void End()
        {
            for(int i=used;i<labels.Count;i++)
                if(labels[i].gameObject.activeSelf)labels[i].gameObject.SetActive(false);
            if(arcIndex<arcs.Count)arcs.RemoveRange(arcIndex,arcs.Count-arcIndex);
            if(written<quads.Count){quads.RemoveRange(written,quads.Count-written);dirty=true;}
            if(dirty)SetVerticesDirty();
            dirty=building=false;
        }

        void Write(Quad q){
            if(written==quads.Count){quads.Add(q);dirty=true;}
            else{
                if(!dirty){
                    Quad old=quads[written];
                    dirty=old.Caps!=q.Caps || old.A!=q.A || old.B!=q.B || old.C!=q.C || old.D!=q.D ||
                          old.Ink.r!=q.Ink.r || old.Ink.g!=q.Ink.g || old.Ink.b!=q.Ink.b || old.Ink.a!=q.Ink.a;
                }
                if(dirty)quads[written]=q;
            }
            written++;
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

        internal TextMeshProUGUI LastLabel {get{return labels[used-1];}}
        // Called only on a hidden HMD. Allocate at most one missing label.
        internal bool ReserveLabel(int target,HmdText style){
            if(labels.Count>=target)return false;
            Begin();
            used=labels.Count;
            Center(450,450,78,26,"",Color.white);
            if(style!=null)style.Apply(this);
            used=0;
            End();
            return true;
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
            Write(new Quad { A=At(left,top), B=At(right,top), C=At(lowerRight,bottom), D=At(lowerLeft,bottom), Ink=ink });
        }

        // The tip-to-notch diagonal divides the centered contact into two triangles.
        public void AircraftMark(Vector2 center,Vector2 dir,float scale,Color ink){
            Vector2 a=center+dir*(6*scale),b=center-dir*(2.5f*scale);
            Vector2 rear=center-dir*(3.5f*scale),wing=new Vector2(-dir.y,dir.x)*(4.8734f*scale);
            Vector2 l=rear-wing,r=rear+wing;
            Write(new Quad{A=At(a.x,a.y),B=At(r.x,r.y),C=At(b.x,b.y),D=At(l.x,l.y),Ink=ink});
        }

        public void Line(float x, float y, float u, float v, Color ink, float thickness = 1f, byte caps=3)
        {
            Vector2 a = At(x, y), b = At(u, v);
            Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized * (.5f * thickness);
            Write(new Quad { A=a+n, B=b+n, C=b-n, D=a-n, Ink=ink, Caps=caps });
        }

        // Moving missile rings miss the per-position cache. Share their 12°
        // samples across pages, preserving the original last endpoint and winding.
        static Vector2[] Samples(float start,float end,int steps){
            var points=new Vector2[steps+1];
            for(int i=0;i<=steps;i++){
                float a=Mathf.Lerp(start,end,(float)i/steps)*Mathf.Deg2Rad;
                points[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            return points;
        }
        static class SmallCircle
        {
            public const int Steps=30;
            public static readonly Vector2[] Points=Samples(0,360,Steps);
        }
        // A changing fill on one dial shifts later dials in the same mesh.
        static class DialScale
        {
            public const int Steps=23;
            public static readonly Vector2[] Points=Samples(137,403,Steps);
        }

        public void Arc(float cx, float cy, float r, float start, float end, Color ink, float thickness)
        {
            bool smallCircle=r<=60 && start==0 && end==360;
            bool dial=r<=60 && start==137 && end==403;
            int steps = smallCircle?SmallCircle.Steps:dial?DialScale.Steps:Mathf.CeilToInt(Mathf.Abs(end-start) / (r > 60 ? 2f : 12f));
            if(steps<=0)return;
            // Reuse an unchanged span only at its original mesh offset.
            if(arcIndex<arcs.Count){
                ArcRun old=arcs[arcIndex];
                if(old.First==written && old.Count==steps && old.X==cx && old.Y==cy &&
                   old.Radius==r && old.Start==start && old.End==end && old.Ink==ink && old.Width==thickness){
                    written+=steps;arcIndex++;return;
                }
            }else arcs.Add(new ArcRun());
            arcs[arcIndex++]=new ArcRun{First=written,Count=steps,X=cx,Y=cy,Radius=r,
                Start=start,End=end,Ink=ink,Width=thickness};
            if(smallCircle || dial){
                var points=smallCircle?SmallCircle.Points:DialScale.Points;
                float px=cx+r*points[0].x,py=cy+r*points[0].y;
                for(int i=1;i<points.Length;i++){
                    float u=cx+r*points[i].x,v=cy+r*points[i].y;
                    Line(px,py,u,v,ink,thickness,0);
                    px=u;py=v;
                }
                return;
            }
            float x = 0, y = 0;
            for (int i=0; i<=steps; i++)
            {
                float a = Mathf.Lerp(start, end, (float)i / steps) * Mathf.Deg2Rad;
                float u = cx + r * Mathf.Cos(a), v = cy + r * Mathf.Sin(a);
                // Adjacent segments share ends; only the outer edges need smoothing.
                if (i > 0) Line(x, y, u, v, ink, thickness,0);
                x=u; y=v;
            }
        }

        // Nose-centered HMD coordinates. Reserve a flag outside the line cap bits.
        const byte FilledTip=4;
        public void Spearhead(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ink){
            Write(new Quad{A=new Vector2(a.x,-a.y),B=new Vector2(b.x,-b.y),
                C=new Vector2(c.x,-c.y),D=new Vector2(d.x,-d.y),Ink=ink,Caps=FilledTip});
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (Quad q in quads)
            {
                if(q.Caps==FilledTip){
                    HmdStroke.Tip(vh,q.A,q.B,q.C,q.D,q.Ink,strokePixel);
                    continue;
                }
                if(strokePixel>0){
                    HmdStroke.Emit(vh,q.A,q.B,q.D,q.Ink,strokePixel,q.Caps);
                    continue;
                }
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
