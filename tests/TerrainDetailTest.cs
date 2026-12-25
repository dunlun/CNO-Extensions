using System;
using UnityEngine;
using UnityEngine.UI;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace UnityEngine {
    class Object {
        public static implicit operator bool(Object obj){return obj!=null;}
        public static void Destroy(GameObject o){o.destroyed=true;}
    }
    class GameObject:Object {public bool activeInHierarchy=true,destroyed;}
    class Sprite:Object {public Object texture=new Object();}
    struct Color32 {public Color32(byte r,byte g,byte b,byte a){}}
}
namespace UnityEngine.UI {
    class Image:UnityEngine.Object {
        public GameObject gameObject=new GameObject();
        public object transform=new object();
        public bool enabled=true,raycastTarget=true;
        public int writes;
        Sprite current;
        public Sprite sprite {get{return current;}set{writes++;current=value;}}
    }
}
namespace CnoEvil.Core {
    static class PortalMFDGraphics {
        public static int created;
        public static Image child;
        public static object parent;
        public static object Stretch(string name,object owner,float inset){
            if(inset!=0)throw new Exception("terrain alignment");
            return parent=owner;
        }
        public static Image AddImage(object rect,Color32 ink,object shape){
            created++;return child=new Image();
        }
    }
}
class MapSettings:UnityEngine.Object {public Sprite MapImage;}
class LevelInfo:UnityEngine.Object {
    public static LevelInfo i;
    public MapSettings LoadedMapSettings;
}
class TerrainDetailTest {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Main(){
        var old=new Sprite();
        var original=new Image{sprite=old};
        var overlay=new CnoExtensions.TerrainDetail(original);
        overlay.Refresh();
        Check(G.created==0 && original.enabled,"no level");
        var map=new MapSettings{MapImage=new Sprite()};
        LevelInfo.i=new LevelInfo{LoadedMapSettings=map};
        original.gameObject.activeInHierarchy=false;
        overlay.Refresh();
        Check(G.created==0,"hidden terrain");
        original.gameObject.activeInHierarchy=true;
        overlay.Refresh();
        var child=G.child;
        Check(!original.enabled && child.enabled && !child.raycastTarget && G.parent==original.transform &&
              child.sprite==map.MapImage && original.sprite==old,"native sprite and transform");
        long start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<10000;i++)overlay.Refresh();
        long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
        Check(bytes==0 && child.writes==1,"steady terrain refresh");
        for(int i=0;i<3;i++){
            map.MapImage=new Sprite();
            overlay.Refresh();
            Check(child.sprite==map.MapImage && G.created==1,"map switch");
        }
        map.MapImage.texture=null;
        overlay.Refresh();
        Check(original.enabled && !child.enabled,"missing texture fallback");
        map.MapImage=new Sprite();
        overlay.Refresh();
        Check(child.enabled && !original.enabled,"recovery");
        overlay.Dispose();
        Check(original.enabled && original.sprite==old && child.gameObject.destroyed,"restore");
        original.enabled=false;
        overlay=new CnoExtensions.TerrainDetail(original);
        overlay.Refresh();overlay.Dispose();
        Check(!original.enabled && G.created==1,"disabled source");
        Console.WriteLine("Terrain: source reuse, map switches, loss and restoration passed; 10000 unchanged updates, zero mock allocations");
    }
}
