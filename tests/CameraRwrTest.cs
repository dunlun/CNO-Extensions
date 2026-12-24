// Minimal stand-ins for the native page lifecycle, compiled with CameraRwr.cs.
using System;
using CnoEvil.Components;
using UnityEngine;
using TMPro;

namespace UnityEngine {
    public class Object {
        public static implicit operator bool(Object o){return o!=null;}
        public static void Destroy(object o){}
    }
    public class CanvasGroup:Object { public float alpha=1; }
    public class Transform:Object {
        public Transform parent;
        public TMP_Text label;
        public CanvasGroup group=new CanvasGroup();
        public bool activeInHierarchy=true;
        public Transform gameObject { get {return this;} }
        public void SetAsLastSibling(){}
        public bool IsChildOf(Transform t){return parent==t;}
        public Transform Find(string name){return name=="Title/Label"?label.transform:null;}
        public T GetComponent<T>() where T:class {return (label as T)??(group as T);}
    }
    public static class Time { public static float time; }
}
namespace TMPro {
    public class TMP_Text:UnityEngine.Object {
        public string text="EOTS";
        public Transform transform=new Transform();
        public TMP_Text(Transform area){
            area.label=this;transform.label=this;transform.parent=area;
        }
    }
}
namespace CnoEvil.Config {
    public class CnoEvilConfig { public enum PortalMFDPage { RWR } }
}
namespace CnoEvil.Components {
    public class TacScreenPortalMFD { public object Aircraft=new object(); }
    public class PortalPage {
        public Transform Root=new Transform();
        public float Width=450,Height=300;
    }
    public class PortalPageRwr:PortalPage {
        public static int created,disposed,ticks;
        public static bool visible;
        public void Create(TacScreenPortalMFD host,Config.CnoEvilConfig.PortalMFDPage id,Transform parent,float w,float h){
            Root.parent=parent;Width=w;Height=h;created++;
        }
        public void SetVisible(bool show){visible=show;}
        public void Tick(float now){if(!visible)throw new Exception("hidden tick");ticks++;}
        public void FrameTick(){}
        public void OnShow(){}
        public void Dispose(){disposed++;}
    }
}
namespace CnoExtensions {
    class FlightSample { public bool MissileAlert; }
    class Instruments {
        public Instruments(TacScreenPortalMFD h,PortalPage p,int index){}
        public bool Valid=true;
        public void Dispose(){}
        public void Refresh(object ac,FlightSample f,bool frames){
            if(!f.MissileAlert)throw new Exception("false warning");
        }
    }
    class CameraTest {
        static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
        public static void Main(){
            var popup=new CameraRwr();
            var host=new TacScreenPortalMFD();
            var cam=new PortalPage();
            cam.Root.parent=new Transform();
            var title=new TMP_Text(cam.Root.parent);
            var f=new FlightSample();
            Action update=()=>popup.Refresh(host,cam,4,f,true);
            update();
            Check(PortalPageRwr.created==0 && title.text=="EOTS","idle");
            f.MissileAlert=true;
            popup.Refresh(host,null,4,f,true);
            Check(PortalPageRwr.created==0,"no camera");
            for(int i=0;i<1000;i++)update();
            Check(PortalPageRwr.created==1 && PortalPageRwr.ticks==1000 && title.text=="RWR","live cached page");
            f.MissileAlert=false;update();
            Check(!PortalPageRwr.visible && title.text=="EOTS","warning clear");
            f.MissileAlert=true;update();
            Check(PortalPageRwr.created==1 && PortalPageRwr.visible,"reuse");
            cam.Root.group.alpha=0;
            popup.Refresh(host,null,4,f,true);
            Check(!PortalPageRwr.visible && title.text=="RWR","manual RWR");
            cam.Root.group.alpha=1;title.text="EOTS";update();
            title.text="TSD";cam.Root.group.alpha=0;
            popup.Refresh(host,null,4,f,true);
            Check(title.text=="TSD" && !PortalPageRwr.visible,"automatic return");
            cam.Root.parent=new Transform();title=new TMP_Text(cam.Root.parent);
            cam.Root.group.alpha=1;cam.Width=360;update();
            Check(PortalPageRwr.created==2 && PortalPageRwr.disposed==1 && title.text=="RWR","resize");
            popup.Dispose();popup.Dispose();
            Check(PortalPageRwr.disposed==2 && !PortalPageRwr.visible && title.text=="EOTS","cleanup");
            Console.WriteLine("Camera RWR lifecycle checks passed");
        }
    }
}
