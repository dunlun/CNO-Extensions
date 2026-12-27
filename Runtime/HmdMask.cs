using System.Collections.Generic;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace CnoExtensions
{
    // Bounds are projected into the same nose-centered, Y-down coordinates as
    // the contacts. Only native instruments are sampled; never edit their alpha.
    sealed class HmdMask
    {
        struct Box { public float left,right,top,bottom; }
        readonly List<Renderer> instruments=new List<Renderer>(128);
        readonly List<Box> boxes=new List<Box>(64);
        readonly List<Box> nearby=new List<Box>(32);
        bool focused;
        float nextScan;
        PhysicalHUDRoot root;

        public void Clear(){
            instruments.Clear();boxes.Clear();nearby.Clear();focused=false;root=null;nextScan=0;
        }
        public void Sample(float scale){
            boxes.Clear();focused=false;
            var live=PhysicalHUDRoot.i;
            if(!live || scale<=0)return;
            if(root!=live || Time.unscaledTime>=nextScan){
                root=live;
                live.GetComponentsInChildren<Renderer>(true,instruments);
                nextScan=Time.unscaledTime+.5f;
            }
            var camera=live.HUDOverlayCamera;
            float w=Screen.width/scale,h=Screen.height/scale;
            foreach(var r in instruments){
                if(!r || !r.enabled || !r.gameObject.activeInHierarchy)continue;
                var bounds=r.localBounds;
                var min=bounds.min;var max=bounds.max;
                var matrix=r.localToWorldMatrix;
                float l=1e9f,t=1e9f,b=-1e9f,right=-1e9f;
                bool behind=false;
                // Flat bounds share corners. Skip only exactly equal coordinates.
                int duplicate=(min.x==max.x?1:0)|(min.y==max.y?2:0)|(min.z==max.z?4:0);
                for(int i=0;i<8;i++){
                    if((i&duplicate)!=0)continue;
                    var corner=new Vector3((i&1)==0?min.x:max.x,(i&2)==0?min.y:max.y,(i&4)==0?min.z:max.z);
                    var v=camera.WorldToViewportPoint(matrix.MultiplyPoint3x4(corner));
                    if(v.z<=0){behind=true;break;}
                    float x=(v.x-.5f)*w,y=(.5f-v.y)*h;
                    l=Mathf.Min(l,x);right=Mathf.Max(right,x);
                    t=Mathf.Min(t,y);b=Mathf.Max(b,y);
                }
                // Open corners can cross the center and either screen edge.
                if(behind || right-l>750 || b-t>750 || right< -w*.5f || l>w*.5f ||
                   b< -h*.5f || t>h*.5f)continue;
                boxes.Add(new Box{left=l-6,right=right+6,top=t-6,bottom=b+6});
            }
        }
        // Filter once per emitter before clipping its individual corner strokes.
        public void Focus(Vector2 p,Vector2 d){
            float left=p.x+Mathf.Min(-80,d.x*168),right=p.x+Mathf.Max(80,d.x*168);
            float top=p.y+Mathf.Min(-80,d.y*168),bottom=p.y+Mathf.Max(80,d.y*168);
            nearby.Clear();
            foreach(var b in boxes)
                if(bottom>=b.top && top<=b.bottom && right>=b.left && left<=b.right)nearby.Add(b);
            focused=true;
        }
        public void Unfocus(){focused=false;}
        public Color Label(float x,float y,float half,Color ink){
            foreach(var b in focused?nearby:boxes)
                if(x+half>=b.left && x-half<=b.right && y+14>=b.top && y-14<=b.bottom){
                    ink.a*=.4f;break;
                }
            return ink;
        }
        static bool Clip(float p,float delta,float low,float high,ref float from,ref float to){
            if(delta==0)return p>=low && p<=high;
            float a=(low-p)/delta,b=(high-p)/delta;
            from=Mathf.Max(from,Mathf.Min(a,b));to=Mathf.Min(to,Mathf.Max(a,b));
            return from<to;
        }
        public void Line(Panel panel,float x,float y,float u,float v,Color ink,float width){
            float dx=u-x,dy=v-y,start=0;
            float left=Mathf.Min(x,u),right=Mathf.Max(x,u),top=Mathf.Min(y,v),bottom=Mathf.Max(y,v);
            Color dim=ink;dim.a*=.4f;
            // Merge overlapping intervals so multiple instruments cannot compound the fade.
            while(start<1){
                float first=1,last=1;
                foreach(var b in focused?nearby:boxes){
                    // Keep equal edges for horizontal and vertical strokes.
                    if(bottom<b.top || top>b.bottom || right<b.left || left>b.right)continue;
                    float a=start,z=1;
                    if(!Clip(x,dx,b.left,b.right,ref a,ref z) || !Clip(y,dy,b.top,b.bottom,ref a,ref z))continue;
                    if(a<first){first=a;last=z;}
                    else if(a==first)last=Mathf.Max(last,z);
                }
                if(first>start)panel.Line(450+x+dx*start,450+y+dy*start,450+x+dx*first,450+y+dy*first,ink,width,Caps(start,first));
                if(last>first)panel.Line(450+x+dx*first,450+y+dy*first,450+x+dx*last,450+y+dy*last,dim,width,Caps(first,last));
                start=last;
            }
        }
        static byte Caps(float a,float b){return (byte)((a==0?1:0)|(b==1?2:0));}
    }
}
