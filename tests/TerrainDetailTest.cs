using System;
using UnityEngine;
using UnityEngine.UI;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace UnityEngine {
    class Object {
        public static implicit operator bool(Object obj){return obj!=null;}
        public static void Destroy(Object o){
            if(o is GameObject)((GameObject)o).destroyed=true;
            if(o is Texture2D)((Texture2D)o).destroyed=true;
        }
    }
    class GameObject:Object {
        public bool activeInHierarchy=true,destroyed;
        public T AddComponent<T>() where T:new(){
            T item=new T();G.created++;G.child=item as RawImage;return item;
        }
    }
    struct Vector2 {
        public float x,y;
        public Vector2(float x,float y){this.x=x;this.y=y;}
        public static bool operator!=(Vector2 a,Vector2 b){return a.x!=b.x||a.y!=b.y;}
        public static bool operator==(Vector2 a,Vector2 b){return !(a!=b);}
        public override int GetHashCode(){return 0;}
        public override bool Equals(object b){return b is Vector2 && this==(Vector2)b;}
    }
    class RectTransform {public GameObject gameObject=new GameObject();public Vector2 anchoredPosition;}
    class Sprite:Object {public Texture2D texture=new Texture2D(4096,4096,TextureFormat.DXT1,false,false);}
    enum ColorSpace {Linear,Gamma}
    static class QualitySettings {public static ColorSpace activeColorSpace=ColorSpace.Linear;}
    namespace Rendering {enum CopyTextureSupport {Basic=1}}
    static class SystemInfo {public static Rendering.CopyTextureSupport copyTextureSupport=Rendering.CopyTextureSupport.Basic;}
    enum TextureFormat {DXT1}
    class Texture2D:Texture {
        public bool isDataSRGB,destroyed;
        public int mipmapCount=1;
        public TextureFormat format;
        public TextureWrapMode wrapMode;
        public FilterMode filterMode;
        public Texture2D(int w,int h,TextureFormat f,bool mip,bool linear){
            width=w;height=h;format=f;isDataSRGB=!linear;
        }
        public void Apply(bool mip,bool release){}
    }
    struct Color32 {public byte alpha; public Color32(byte r,byte g,byte b,byte a){alpha=a;}}
    enum RenderTextureFormat {ARGB32}
    enum FilterMode {Bilinear,Trilinear}
    enum TextureWrapMode {Clamp}
    class Texture:Object {public int width=4096,height=4096;}
    class RenderTexture:Texture {
        public static RenderTexture active;
        public static int temps,mips;
        public static bool fail;
        public string name;
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        public bool useMipMap,autoGenerateMips,created;
        public RenderTexture(int w,int h,int d,RenderTextureFormat f){width=w;height=h;}
        public bool Create(){return created=!fail;}
        public void Release(){created=false;}
        public bool IsCreated(){return created;}
        public void GenerateMips(){mips++;}
        public static RenderTexture GetTemporary(int w,int h,int d,RenderTextureFormat f){
            temps++;return new RenderTexture(w,h,d,f);
        }
        public static void ReleaseTemporary(RenderTexture t){temps--;}
    }
    static class Graphics {
        public static int copies;
        public static void CopyTexture(Texture2D src,Texture2D dst){
            if(!src.isDataSRGB || dst.isDataSRGB || src.width!=dst.width || src.height!=dst.height)
                throw new Exception("gamma copy");
            copies++;
        }
        public static void Blit(Texture a,RenderTexture b){
            if(a.width!=2*b.width||a.height!=2*b.height)throw new Exception("downsample");
            RenderTexture.active=b;
        }
    }
    static class Debug {public static void Log(string message){} public static void LogWarning(string message){}}
}
class Aircraft:UnityEngine.Object {
    public float x=300,y=100,z=-200;
    public int reads;
    public Aircraft GlobalPosition(){reads++;return this;}
}
namespace UnityEngine.UI {
    class Image:UnityEngine.Object {
        public GameObject gameObject=new GameObject();
        public object transform=new object();
        public RectTransform rectTransform=new RectTransform();
        public bool enabled=true,raycastTarget=true;
        public int writes;
        Sprite current;
        public Sprite sprite {get{return current;}set{writes++;current=value;}}
    }
    class RawImage:Image {
        public Color32 color;
        Texture current;
        public Texture texture {get{return current;}set{writes++;current=value;}}
    }
}
namespace CnoEvil.Core {
    static class PortalMFDGraphics {
        public static int created;
        public static RawImage child;
        public static object parent;
        public static RectTransform Stretch(string name,object owner,float inset){
            if(inset!=0)throw new Exception("terrain alignment");
            parent=owner;return new RectTransform();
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
        var cache=child.texture as RenderTexture;
        Check(!original.enabled && child.enabled && !child.raycastTarget && G.parent==original.transform &&
              child.color.alpha==222 && original.sprite==old,"terrain tint and transform");
        Check(cache.width==2048 && cache.height==2048 && cache.useMipMap && cache.filterMode==FilterMode.Trilinear &&
              RenderTexture.active==null && RenderTexture.mips==1,"mip chain");
        var ac=new Aircraft();
        var position=new CnoExtensions.MapPosition();
        overlay.Move(ac,position,.5f);
        Check(original.rectTransform.anchoredPosition==new Vector2(-150,100),"terrain translation");
        long start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<10000;i++){position.BeginFrame();overlay.Refresh();ac.x++;overlay.Move(ac,position,.5f);}
        long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
        Check(bytes==0 && child.writes==1 && RenderTexture.mips==1,"steady terrain refresh");
        overlay.Refresh(5);
        Check(child.texture==map.MapImage.texture,"close range");
        overlay.Refresh(80);
        Check(child.texture==cache && RenderTexture.mips==1,"zoom reuse");
        for(int i=0;i<3;i++){
            map.MapImage=new Sprite();
            map.MapImage.texture.width=i==0?4096:8192;
            map.MapImage.texture.height=i==2?8192:4096;
            overlay.Refresh();
            Check(child.texture.width==2048 && child.texture.height==(i==1?1024:2048) &&
                  !cache.created && RenderTexture.temps==0 && G.created==1,"map switch");
            cache=(RenderTexture)child.texture;
        }
        cache.Release();
        overlay.Refresh();
        Check(cache.created && RenderTexture.mips==5,"lost render target recovery");
        Check(CnoExtensions.TerrainFilter.RetainedKiB==21845,"lost target double count");
        RenderTexture.fail=true;
        map.MapImage=new Sprite();
        overlay.Refresh();
        Check(child.texture==map.MapImage.texture && !cache.created,"GPU fallback");
        RenderTexture.fail=false;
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
        original.enabled=true;
        overlay=new CnoExtensions.TerrainDetail(original);
        CnoExtensions.TerrainFilter.Brightness=1;
        overlay.Refresh();
        var bottom=G.child;
        CnoExtensions.TerrainFilter.Brightness=1.5f;
        overlay.Refresh();
        var top=G.child;
        double a=top.color.alpha/255.0,b=bottom.color.alpha/255.0*(1-a);
        Check(Math.Abs(a+b-222.0/255)<.003 && Math.Abs((a*.5+b*.214041)/(.214041*222/255)-1.5)<.01,"midtone lift");
        int builds=RenderTexture.mips;
        start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<10000;i++){position.BeginFrame();overlay.Refresh();ac.x++;overlay.Move(ac,position,.5f);}
        bytes=GC.GetAllocatedBytesForCurrentThread()-start;
        Check(bytes==0 && top.writes==1 && bottom.writes==1,"gamma steady state");
        var second=new Image();
        var other=new CnoExtensions.TerrainDetail(second);
        other.Refresh(5);
        ac.reads=0;
        start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<10000;i++){
            position.BeginFrame();
            ac.x+=1.25f;ac.y-=.5f;ac.z-=2.75f;
            if(i%10==0)Check(position.Altitude(ac)==ac.y,"shared altitude");
            float scale=i%2==0?132f/5000:132f/80000;
            overlay.Move(ac,position,132f/40000);
            other.Move(ac,position,scale);
            Check(original.rectTransform.anchoredPosition==new Vector2(-ac.x*(132f/40000),-ac.z*(132f/40000)) &&
                second.rectTransform.anchoredPosition==new Vector2(-ac.x*scale,-ac.z*scale),"mixed range translation");
        }
        bytes=GC.GetAllocatedBytesForCurrentThread()-start;
        Check(ac.reads==10000 && bytes==0,"one position per active frame");
        var replacement=new Aircraft{y=777};
        Check(position.Altitude(replacement)==777 && replacement.reads==1,"position ownership");
        position.BeginFrame();
        second.gameObject.activeInHierarchy=false;
        other.Move(ac,position,.5f);
        Check(ac.reads==10000,"hidden map sampled position");
        other.Dispose();
        Console.WriteLine("10000 mixed zoom frames: 20000 translations and 1000 altitude readings, 10000 position samples, zero mock allocations");
        CnoExtensions.TerrainFilter.Brightness=1;
        overlay.Refresh();
        Check(!top.enabled && bottom.color.alpha==222,"original brightness");
        CnoExtensions.TerrainFilter.Brightness=2;
        overlay.Refresh(5);
        overlay.Refresh(40);
        Check(top.enabled && Graphics.copies==1 && RenderTexture.mips==builds,"cache reuse");
        CnoExtensions.TerrainFilter.Trim(14);
        Check(((RenderTexture)top.texture).created,"short page switch");
        CnoExtensions.TerrainFilter.Trim(15);
        Check(!((RenderTexture)top.texture).created && !((RenderTexture)bottom.texture).created,"idle release");
        overlay.Refresh();
        Check(((RenderTexture)top.texture).created && Graphics.copies==2,"idle recovery");
        overlay.Dispose();
        Check(top.gameObject.destroyed && bottom.gameObject.destroyed,"gamma cleanup");
        CnoExtensions.TerrainFilter.Release();
        for(int mapIndex=0;mapIndex<3;mapIndex++){
            int width=mapIndex==0?4096:8192,height=mapIndex==2?8192:4096;
            var input=new Texture2D(width,height,TextureFormat.DXT1,false,false);
            CnoExtensions.TerrainFilter.Trim(0);
            var far=(RenderTexture)CnoExtensions.TerrainFilter.Get(input,40);
            var farLift=(RenderTexture)CnoExtensions.TerrainFilter.Lift(40);
            int filteredKiB=mapIndex==1?21845:43690;
            int nearKiB=width*height/2048;
            Check(CnoExtensions.TerrainFilter.RetainedKiB==filteredKiB+nearKiB,"initial memory");
            CnoExtensions.TerrainFilter.Get(input,5);
            var near=(Texture2D)CnoExtensions.TerrainFilter.Lift(5);
            int copies=Graphics.copies;
            for(int i=1;i<=60;i++){
                CnoExtensions.TerrainFilter.Trim(i);
                Check(CnoExtensions.TerrainFilter.Get(input,40)==far &&
                      CnoExtensions.TerrainFilter.Lift(40)==farLift,"shared far views");
                if(i<=30){
                    Check(CnoExtensions.TerrainFilter.Get(input,5)==input &&
                          CnoExtensions.TerrainFilter.Lift(5)==near && !near.destroyed,"mixed zoom");
                }
                Check(near.destroyed==(i>=45) && !input.destroyed && Graphics.copies==copies,"direct expiry");
            }
            Check(far.created && farLift.created,"far retained");
            Check(CnoExtensions.TerrainFilter.RetainedKiB==filteredKiB,"far memory");
            CnoExtensions.TerrainFilter.Get(input,5);
            near=(Texture2D)CnoExtensions.TerrainFilter.Lift(5);
            Check(Graphics.copies==copies+1 && !near.destroyed,"direct recovery");
            for(int i=61;i<=76;i++){
                CnoExtensions.TerrainFilter.Trim(i);
                CnoExtensions.TerrainFilter.Get(input,5);
                Check(CnoExtensions.TerrainFilter.Lift(5)==near && !near.destroyed,"near retained");
            }
            Check(!far.created && !farLift.created,"far expiry");
            Check(CnoExtensions.TerrainFilter.RetainedKiB==nearKiB,"near memory");
            CnoExtensions.TerrainFilter.Get(input,40);
            var rebuilt=(RenderTexture)CnoExtensions.TerrainFilter.Lift(40);
            Check(rebuilt.created && Graphics.copies==copies+1,"far recovery");
            CnoExtensions.TerrainFilter.Release();
            Check(!input.destroyed && near.destroyed && !rebuilt.created,"borrowed source");
            Check(CnoExtensions.TerrainFilter.RetainedKiB==0,"released memory");
        }
        Console.WriteLine("All three map sizes: shared zoom, independent expiry and recovery passed");
        Console.WriteLine("Terrain: brightness, motion, mip reuse, zoom, map changes and fallback passed; 10000 moving updates, zero mock allocations");
    }
}
