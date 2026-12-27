using UnityEngine;

namespace CnoExtensions
{
    // Rotation only: a receiver direction is not a point at an assumed distance.
    struct HmdView
    {
        Vector3 right,up,forward;
        float focal,width,height;
        public float Yaw;
        public static HmdView Read(){
            var camera=NuclearOption.PhysicalHUD.PhysicalHUDRoot.i.MainCamera;
            if(!camera)return default(HmdView);
            var t=camera.transform;
            return new HmdView(t.right,t.up,t.forward,camera.fieldOfView,Screen.width,Screen.height);
        }
        public HmdView(Vector3 r,Vector3 u,Vector3 f,float degrees,int w,int h){
            right=r;up=u;forward=f;
            float scale=Mathf.Max(.01f,Mathf.Min(w/900f,h/1440f));
            width=w*.5f/scale;height=h*.5f/scale;
            float a=degrees*Mathf.Deg2Rad*.5f;
            focal=degrees>0 && degrees<180?height*Mathf.Cos(a)/Mathf.Sin(a):0;
            Yaw=Mathf.Atan2(f.x,f.z);
        }
        public bool Valid{get{return focal>0 && width>=440 && height>=710;}}
        public bool Same(HmdView b){
            return focal==b.focal && width==b.width && height==b.height &&
                right==b.right && up==b.up && forward==b.forward;
        }
        static float Dot(Vector3 a,Vector3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
        public static bool Direction(Vector3 v){
            float n=Dot(v,v);
            return n>1e-8f && !float.IsInfinity(n);
        }
        public Vector2 Strip(float bearing,out int side){
            float delta=Mathf.Repeat(bearing-Yaw+Mathf.PI,2*Mathf.PI)-Mathf.PI;
            float x=delta*width/Mathf.Atan2(width,focal);
            float limit=width-110;
            side=x>limit?1:x< -limit?-1:0;
            return new Vector2(Mathf.Max(-limit,Mathf.Min(limit,x)),height-76);
        }
        public Vector2 Project(Vector3 v,out Vector2 arrow,out bool edge){
            float x=Dot(v,right),y=-Dot(v,up),z=Dot(v,forward);
            float w=width-142,h=height-242;
            edge=z<=0 || Mathf.Abs(x)*focal>w*z || Mathf.Abs(y)*focal>h*z;
            if(!edge){
                arrow=Vector2.zero;
                return new Vector2(x*focal/z,y*focal/z);
            }
            // Behind the pilot, converge on a left/right turn even very
            // close to the antipode. Never mirror a rear return onto the nose.
            if(z<0){
                float rear=z*z/Mathf.Sqrt(Dot(v,v));
                x+=x<0?-rear:rear;
            }
            arrow=new Vector2(x,y).normalized;
            float fit=Mathf.Max(Mathf.Abs(x)/w,Mathf.Abs(y)/h);
            return new Vector2(x/fit,y/fit);
        }
        public bool Fits(Vector2 p){return Mathf.Abs(p.x)<=width-141 && Mathf.Abs(p.y)<=height-241;}
    }
}
