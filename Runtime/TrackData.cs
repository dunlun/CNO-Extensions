using System;
using System.Collections.Generic;
using System.Reflection;
using CnoEvil.Components;
using CnoEvil.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CnoExtensions
{
    static class TrackVector
    {
        public static bool Fresh(float now,float stamp){
            return stamp>0 && now>=stamp && now-stamp<4;
        }
        // Horizontal ground motion in heading-up coordinates, positive Y down.
        public static Vector2 Project(Vector3 v,Vector3 nose,float scale){
            float norm=nose.x*nose.x+nose.z*nose.z;
            if(!(norm>1e-6f))return Vector2.zero;
            float k=scale/Mathf.Sqrt(norm);
            return new Vector2((v.x*nose.z-v.z*nose.x)*k,-(v.x*nose.x+v.z*nose.z)*k);
        }
        public static void Draw(Panel panel,Vector2 origin,Vector2 dir,float length,float gap,Color ink){
            if(!(length>gap+5) || float.IsInfinity(length))return;
            Vector2 normal=new Vector2(-dir.y,dir.x);
            Vector2 start=origin+dir*gap,end=origin+dir*length;
            panel.Line(start.x,start.y,end.x,end.y,ink,1.35f);
            for(int i=1;i<=2;i++){
                float d=length*i/3;
                if(d<gap+2 || length-d<5)continue;
                Vector2 mark=origin+dir*d,a=mark-normal*2.4f,b=mark+normal*2.4f;
                panel.Line(a.x,a.y,b.x,b.y,ink,1.2f);
            }
            for(int s=-1;s<=1;s+=2){
                Vector2 wing=end-dir*4+normal*(s*2.6f);
                panel.Line(end.x,end.y,wing.x,wing.y,ink,1.35f);
            }
        }
    }

    sealed partial class Instruments
    {
        public bool TrackData;
        const BindingFlags TrackFlags=BindingFlags.NonPublic|BindingFlags.Instance;
        static readonly FieldInfo PoolField=typeof(PortalPagePlan).GetField("_symbols",TrackFlags);
        static readonly FieldInfo ItemsField=typeof(PortalSymbolPool).GetField("_items",TrackFlags);
        sealed class TrackLayer
        {
            public Panel Panel;
            public float Scale,HalfHeight;
            public List<PortalSymbolPool.Item> Items;
            public readonly Dictionary<Unit,PortalContact> Live=new Dictionary<Unit,PortalContact>(64);
            public readonly Readout[] Speed=new Readout[16],Altitude=new Readout[16];
            public readonly Rect[] Boxes=new Rect[100];
            public int Count,Used;
            Image hiddenIcon,hiddenRing;
            readonly Dictionary<TMP_FontAsset,Material> materials=new Dictionary<TMP_FontAsset,Material>(2);
            static readonly int Dilate=Shader.PropertyToID("_FaceDilate");
            public void Label(float x,float y,float size,string text,Color ink){
                Panel.Center(x,y,64,size,text,ink);
                var label=Panel.LastLabel;
                var face=label.font;
                if(!face)return;
                Material thin;
                if(!materials.TryGetValue(face,out thin)){
                    // Font replacement can occur after the first refresh. Share a
                    // lightweight SDF preset without altering the cockpit material.
                    var source=face.material;
                    if(!source || !source.HasProperty(Dilate))return;
                    thin=new Material(source);
                    thin.SetFloat(Dilate,source.GetFloat(Dilate)-.12f);
                    materials.Add(face,thin);
                }
                if(label.fontSharedMaterial!=thin)label.fontSharedMaterial=thin;
            }
            static void Cover(ref Image previous,Image next){
                if(previous==next)return;
                if(previous)previous.enabled=true;
                previous=null;
                if(next && next.enabled){previous=next;next.enabled=false;}
            }
            public void Replace(Image icon,Image ring){
                Cover(ref hiddenIcon,icon);
                Cover(ref hiddenRing,ring);
            }
            public void Dispose(){
                Replace(null,null);
                if(Panel){Panel.gameObject.SetActive(false);UnityEngine.Object.Destroy(Panel.gameObject);}
                foreach(var material in materials.Values)UnityEngine.Object.Destroy(material);
                materials.Clear();
            }
        }
        TrackLayer tracks;
        void BindTracks(TMP_FontAsset font,float native){
            if(PoolField==null || ItemsField==null || contacts==null)return;
            var pool=PoolField.GetValue(Page) as PortalSymbolPool;
            if(pool==null)return;
            var items=ItemsField.GetValue(pool) as List<PortalSymbolPool.Item>;
            if(items==null)return;
            var clip=grid.transform.parent;
            tracks=new TrackLayer{Items=items,Scale=radius/native,HalfHeight=Mathf.Min(cy-26,h-4-cy)};
            restore.Add(tracks.Dispose);
            tracks.Panel=Panel.Create(clip,font,"ContactData",Vector2.zero,new Vector2(w,h)*(native/radius),w,h);
            tracks.Panel.transform.SetSiblingIndex(grid.transform.GetSiblingIndex()+1);
        }
        void DrawTracks(Aircraft ac,Vector3 nose,float km,bool selected){
            var t=tracks;
            if(t==null)return;
            t.Panel.Begin();
            t.Live.Clear();t.Count=t.Used=0;
            Image replace=null,ring=null;
            if(TrackData && ac.NetworkHQ && km>=5 && km<=80){
                foreach(var c in contacts)
                    if(c.Hostile && c.Live && !c.PassiveFix && !c.Unlocated && c.Unit is Aircraft && c.Unit)
                        t.Live[c.Unit]=c;
                if(t.Live.Count>0){
                    Unit primary=null;
                    var targets=selected?CombatHUD.i.GetTargetList():null;
                    if(targets!=null && targets.Count>0)primary=targets[0];
                    float now=Time.timeSinceLevelLoad;
                    // Use the pool's actual displayed positions, including CNO smoothing
                    // and visibility caps. Never fetch positions from remote aircraft.
                    t.Boxes[t.Count++]=new Rect(-9,-12,18,24);
                    foreach(var item in t.Items){
                        if(!item.Root || !item.Root.gameObject.activeSelf)break;
                        Vector2 pos=item.Root.anchoredPosition*t.Scale;
                        if(t.Count<81)t.Boxes[t.Count++]=new Rect(pos.x-6,-pos.y-6,12,12);
                    }
                    for(int pass=0;pass<2;pass++){
                        foreach(var item in t.Items){
                            if(t.Used>=t.Speed.Length || !item.Root || !item.Root.gameObject.activeSelf)break;
                            if(!(item.Unit is Aircraft) || !item.Icon || !item.Icon.gameObject.activeInHierarchy)continue;
                            bool locked=item.Lock && item.Lock.gameObject.activeInHierarchy;
                            if(locked!=(pass==0) || (locked && item.Unit!=primary))continue;
                            PortalContact c;
                            if(!t.Live.TryGetValue(item.Unit,out c))continue;
                            Vector2 p=item.Root.anchoredPosition*t.Scale;
                            p.y=-p.y;
                            if(Mathf.Abs(p.x)>w*.5f-4 || Mathf.Abs(p.y)>t.HalfHeight)continue;
                            TriangulationTrack track;
                            if(!RWRTriangulationProcessor.TryPeekTrack(ac.NetworkHQ,item.Unit,out track) ||
                               track==null || track.LastKnownFromFix || !track.HasRecentPreciseContact ||
                               !TrackVector.Fresh(now,track.LastPreciseContactTime) ||
                               !CnoEvil.Patches.UnitMapIcon_UpdateIcon_Patch.IsLocated(track))continue;
                            Vector3 v=track.LastPreciseVelocity;
                            float speed=Mathf.Sqrt(v.x*v.x+v.z*v.z);
                            bool hasSpeed=c.HasVelocity && TrackVector.Fresh(now,track.LastPreciseVelocityTime) &&
                                          speed>10 && !float.IsInfinity(speed);
                            float alt=track.LastKnownGlobalPosition.y;
                            bool hasAlt=TrackVector.Fresh(now,track.LastKnownTime) && !float.IsNaN(alt) && !float.IsInfinity(alt);
                            if(!hasSpeed && !hasAlt)continue;
                            Color ink=locked?item.Lock.color:item.Icon.color;
                            Vector2 center=p+new Vector2(w*.5f,h*.5f);
                            if(locked){
                                ring=item.Lock;
                                t.Panel.Arc(center.x,center.y,9.33f*t.Scale,0,360,ink,1.05f*t.Scale);
                            }
                            if(locked && hasSpeed){
                                Vector2 delta=TrackVector.Project(v,nose,30*radius/(km*1000));
                                float len=delta.magnitude;
                                if(len>0 && !float.IsInfinity(len)){
                                    Vector2 dir=delta*(1/len);
                                    TrackVector.Draw(t.Panel,center,dir,len,11.4f*t.Scale,ink);
                                    replace=item.Icon;
                                    t.Panel.AircraftMark(center,dir,t.Scale,item.Icon.color);
                                }
                            }
                            float size=locked?8.91f:7.695f;
                            float offset=(locked?12:7)*t.Scale+size*.46f+1;
                            float half=DisplayUnits.Metric?size*2.65f:size*2.2f;
                            Rect box=new Rect(p.x-half,p.y-offset-size*.55f,2*half,2*offset+size*1.1f);
                            if(box.xMin<4-w*.5f || box.xMax>w*.5f-4 || box.yMin< -t.HalfHeight || box.yMax>t.HalfHeight)continue;
                            if(!locked){
                                if(Mathf.Abs(p.x)>w*.5f-80-half && Mathf.Abs(p.y)>t.HalfHeight-58)continue;
                                bool crowded=false;
                                for(int j=0;j<t.Count;j++){
                                    if(j>0 && j<=80 && j<=t.Items.Count && t.Items[j-1]==item)continue;
                                    if(box.Overlaps(t.Boxes[j])){crowded=true;break;}
                                }
                                if(crowded)continue;
                            }
                            t.Boxes[t.Count++]=box;
                            int slot=t.Used++;
                            if(hasSpeed)t.Label(center.x,center.y-offset,size,
                                t.Speed[slot].WithUnit(Mathf.RoundToInt(DisplayUnits.Air(speed)),DisplayUnits.Speed),ink);
                            if(hasAlt)t.Label(center.x,center.y+offset,size,
                                t.Altitude[slot].WithUnit(Mathf.RoundToInt(DisplayUnits.Alt(alt)),DisplayUnits.Height),ink);
                        }
                    }
                }
            }
            t.Replace(replace,ring);
            t.Panel.End();
        }
    }
}
