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

    // Per-map scratch space in nose-centered, Y-down page units. Cache only
    // relative positions, never the readings or the aircraft's coordinates.
    sealed class HybridLabels
    {
        public static float TextSize(bool selected,int percent){
            return (selected?8.91f:7.695f)*(percent/100f);
        }
        struct Box {public float x,y,hw,hh;}
        struct Anchor {public object owner;public Vector2 delta;}
        public struct Placement {public Vector2 Speed,Altitude,End;public bool Leader;}
        Box[] boxes=new Box[128];
        Anchor[] old=new Anchor[16],current=new Anchor[16];
        int count,previous,stored;
        float width,height;
        static readonly Vector2[] rays=Directions();
        static Vector2[] Directions(){
            var result=new Vector2[24];
            for(int i=0;i<24;i++){
                float a=((i+1)/2)*(i%2==0?-15:15)*Mathf.Deg2Rad;
                result[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            return result;
        }
        public void Begin(float halfWidth,float halfHeight){
            var swap=old;old=current;current=swap;
            Array.Clear(current,0,previous);
            previous=stored;stored=count=0;
            width=halfWidth-4;height=halfHeight;
            Reserve(Vector2.zero,9,12);
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
                Reserve(new Vector2(x*(halfWidth-40),y*(height-25)),40,25);
        }
        public void Reserve(Vector2 p,float hw,float hh){
            if(count==boxes.Length)Array.Resize(ref boxes,count*2);
            boxes[count++]=new Box{x=p.x,y=p.y,hw=hw,hh=hh};
        }
        // Runways yield to the completed contact layout. Check both the page
        // axes and the strip axes so a long diagonal can pass beside a label.
        public bool ClearStrip(Vector2 p,Vector2 axis,float half,float across){
            float x=Mathf.Abs(axis.x),y=Mathf.Abs(axis.y);
            float hw=x*half+y*across,hh=y*half+x*across;
            if(!(Mathf.Abs(p.x)+hw<=width && Mathf.Abs(p.y)+hh<=height))return false;
            for(int i=0;i<count;i++){
                var b=boxes[i];
                float dx=p.x-b.x,dy=p.y-b.y;
                if(Mathf.Abs(dx)>hw+b.hw || Mathf.Abs(dy)>hh+b.hh)continue;
                if(Mathf.Abs(dx*axis.x+dy*axis.y)<=half+x*b.hw+y*b.hh &&
                   Mathf.Abs(dx*axis.y-dy*axis.x)<=across+y*b.hw+x*b.hh)return false;
            }
            return true;
        }
        bool Free(Vector2 p,float hw,float hh){
            if(!(Mathf.Abs(p.x)+hw<=width && Mathf.Abs(p.y)+hh<=height))return false;
            // Most rejected candidates hit a recently placed reading.
            for(int j=count-1;j>=0;j--)
                if(Mathf.Abs(p.x-boxes[j].x)<hw+boxes[j].hw &&
                   Mathf.Abs(p.y-boxes[j].y)<hh+boxes[j].hh)return false;
            return true;
        }
        bool Local(Vector2 origin,float offset,float hw,float hh,bool selected,out Vector2 p){
            p=new Vector2(origin.x,origin.y+offset);
            if(hw==0 || Free(p,hw,hh))return true;
            if(selected)for(int i=1;i<=9;i++){
                p.y=origin.y+offset+(offset<0?-3:3)*i;
                if(Free(p,hw,hh))return true;
            }
            p.y=origin.y+offset;
            float step=origin.x<0?-5:5;
            for(int i=1;i<=3;i++){
                p.x=origin.x+i*step;if(Free(p,hw,hh))return true;
                p.x=origin.x-i*step;if(Free(p,hw,hh))return true;
            }
            return false;
        }
        bool FindPair(object owner,Vector2 p,float hw,float hh,out Vector2 pos){
            for(int i=0;i<previous;i++)if(ReferenceEquals(old[i].owner,owner)){
                pos=p+old[i].delta;
                if(Free(pos,hw,hh))return true;
                break;
            }
            float sign=p.x<0?-1:1;
            for(float radius=hw+10;radius<155;radius+=6)
                for(int j=0;j<rays.Length;j++){
                    pos=new Vector2(p.x+sign*rays[j].x*radius,p.y+rays[j].y*radius);
                    if(Free(pos,hw,hh))return true;
                }
            // Near a corner a dense group can exhaust the local search.
            for(float y=-height+hh;y<=height-hh;y+=hh)
                for(float x=-width+hw;x<=width-hw;x+=hw){
                    pos=new Vector2(x,y);
                    if(Free(pos,hw,hh))return true;
                }
            pos=Vector2.zero;return false;
        }
        public bool Place(object owner,Vector2 origin,bool selected,float scale,float size,
                          float speedWidth,float altWidth,out Placement result){
            result=new Placement();
            if(speedWidth<=0 && altWidth<=0)return false;
            float hh=size*.48f+1,offset=(selected?12:7)*scale+hh;
            if(Local(origin,-offset,speedWidth,hh,selected,out result.Speed) &&
               Local(origin,offset,altWidth,hh,selected,out result.Altitude)){
                if(speedWidth>0)Reserve(result.Speed,speedWidth,hh);
                if(altWidth>0)Reserve(result.Altitude,altWidth,hh);
                return true;
            }
            float hw=Mathf.Max(speedWidth,altWidth);
            float step=speedWidth>0 && altWidth>0?hh:0;
            Vector2 pos;
            if(!FindPair(owner,origin,hw,hh+step+1,out pos))return false;
            Reserve(pos,hw,hh+step+1);
            var delta=pos-origin;
            if(stored<current.Length)current[stored++]=new Anchor{owner=owner,delta=delta};
            result.Speed=new Vector2(pos.x,pos.y-step);
            result.Altitude=new Vector2(pos.x,pos.y+step);
            // Stop the line at the closest edge, outside the actual glyphs.
            result.End=new Vector2(pos.x-Mathf.Max(-hw,Mathf.Min(hw,delta.x)),
                pos.y-Mathf.Max(-hh-step,Mathf.Min(hh+step,delta.y)));
            result.Leader=true;
            return true;
        }
    }

    sealed partial class Instruments
    {
        public bool TrackData;
        public float SelectedTextSize,OtherTextSize;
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
            public readonly HybridLabels Layout=new HybridLabels();
            public int Used;
            Image hiddenIcon,hiddenRing;
            readonly Dictionary<TMP_FontAsset,Material> materials=new Dictionary<TMP_FontAsset,Material>(2);
            static readonly int Dilate=Shader.PropertyToID("_FaceDilate");
            public void Label(float x,float y,float size,string text,Color ink){
                Panel.Center(x,y,Mathf.Max(64,size*.62f*text.Length+2),size,text,ink);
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
        List<PortalSymbolPool.Item> mapSymbols;
        void BindTracks(TMP_FontAsset font,float native){
            if(PoolField==null || ItemsField==null || contacts==null)return;
            var pool=PoolField.GetValue(Page) as PortalSymbolPool;
            if(pool==null)return;
            var items=ItemsField.GetValue(pool) as List<PortalSymbolPool.Item>;
            mapSymbols=items;
            if(items==null || rotor)return;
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
            t.Live.Clear();t.Used=0;
            t.Layout.Begin(w*.5f,t.HalfHeight);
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
                    var north=TrackVector.Project(new Vector3(0,0,1),nose,radius-14);
                    for(int i=0;i<4;i++){
                        t.Layout.Reserve(north,6,7);
                        north=new Vector2(-north.y,north.x);
                    }
                    foreach(var item in t.Items){
                        if(!item.Root || !item.Root.gameObject.activeSelf)break;
                        Vector2 pos=item.Root.anchoredPosition*t.Scale;
                        float pad=(item.Unit==primary && primary?10:6)*t.Scale;
                        t.Layout.Reserve(new Vector2(pos.x,-pos.y),pad,pad);
                    }
                    for(int pass=0;pass<2;pass++){
                        foreach(var item in t.Items){
                            if(t.Used>=t.Speed.Length || !item.Root || !item.Root.gameObject.activeSelf)break;
                            if(!(item.Unit is Aircraft) || !item.Icon || !item.Icon.gameObject.activeInHierarchy)continue;
                            bool locked=item.Unit==primary && item.Lock && item.Lock.gameObject.activeInHierarchy;
                            if(locked!=(pass==0))continue;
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
                            float size=locked?SelectedTextSize:OtherTextSize;
                            int slot=t.Used;
                            string above=hasSpeed?t.Speed[slot].WithUnit(Mathf.RoundToInt(DisplayUnits.Air(speed)),DisplayUnits.Speed):null;
                            string below=hasAlt?t.Altitude[slot].WithUnit(Mathf.RoundToInt(DisplayUnits.Alt(alt)),DisplayUnits.Height):null;
                            HybridLabels.Placement placement;
                            if(!t.Layout.Place(item.Unit,p,locked,t.Scale,size,
                                hasSpeed?size*.31f*above.Length+1:0,hasAlt?size*.31f*below.Length+1:0,out placement))continue;
                            t.Used++;
                            Vector2 origin=new Vector2(w*.5f,h*.5f);
                            if(placement.Leader){
                                Vector2 delta=placement.End-p;
                                float gap=(locked?10:6)*t.Scale;
                                if(delta.sqrMagnitude>gap*gap){
                                    Vector2 start=center+delta.normalized*gap,end=origin+placement.End;
                                    t.Panel.Line(start.x,start.y,end.x,end.y,ink,.85f);
                                }
                            }
                            if(hasSpeed)t.Label(origin.x+placement.Speed.x,origin.y+placement.Speed.y,size,above,ink);
                            if(hasAlt)t.Label(origin.x+placement.Altitude.x,origin.y+placement.Altitude.y,size,below,ink);
                        }
                    }
                }
            }
            t.Replace(replace,ring);
            t.Panel.End();
        }
    }
}
