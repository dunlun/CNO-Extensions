using UnityEngine;
using UnityEngine.Rendering;
using CnoExtensions;

namespace UnityEngine {
    class Object {
        public bool dead;
        public static implicit operator bool(Object o){return o!=null&&!o.dead;}
        public static void Destroy(Object o){o.dead=true;}
    }
    struct Rect {
        public float x,y,width,height;
        public Rect(float a,float b,float w,float h){x=a;y=b;width=w;height=h;}
        public static Rect MinMaxRect(float l,float b,float r,float t){return new Rect(l,b,r-l,t-b);}
    }
    struct Vector2 {public Vector2(float x,float y){}}
    struct Color32 {
        public byte r,g,b,a;
        public Color32(byte R,byte G,byte B,byte A){r=R;g=G;b=B;a=A;}
    }
    enum TextureFormat {RGBA32}
    enum RenderTextureFormat {ARGB32}
    enum RenderTextureReadWrite {sRGB}
    enum TextureWrapMode {Clamp}
    enum FilterMode {Trilinear}
    enum SpriteMeshType {FullRect}
    class Texture2D:Object {
        public int width,height;
        public TextureWrapMode wrapMode;
        public FilterMode filterMode;
        public float mipMapBias;
        public Color32[] pixels;
        public static int reads;
        public Texture2D(int w,int h,TextureFormat f,bool m){width=w;height=h;}
        public void ReadPixels(Rect r,int x,int y,bool m){reads++;}
        public Color32[] GetPixels32(){return Test.Pixels();}
        public void SetPixels32(Color32[] p){pixels=p;}
        public void Apply(bool a,bool b){}
    }
    class Sprite:Object {
        public Texture2D texture=new Texture2D(32,32,TextureFormat.RGBA32,false);
        public Rect rect=new Rect(0,0,32,32);
        public bool packed=false;
        public static Sprite Create(Texture2D t,Rect r,Vector2 v,int a,int b,SpriteMeshType m){return new Sprite{texture=t,rect=r};}
    }
    class RenderTexture:Object {
        public static RenderTexture active;
        public static int live;
        public static RenderTexture GetTemporary(int w,int h,int d,RenderTextureFormat f,RenderTextureReadWrite s){live++;return new RenderTexture();}
        public static void ReleaseTemporary(RenderTexture t){if(t.dead)throw new System.Exception();t.dead=true;live--;}
    }
    static class SystemInfo {public static bool supportsAsyncGPUReadback=true;}
    static class Debug {public static void LogWarning(string s){throw new System.Exception(s);}}
    static class Graphics {public static void Blit(Texture2D t,RenderTexture r,Vector2 a,Vector2 b){RenderTexture.active=r;}}
    static class Mathf {
        public static int RoundToInt(float x){return (int)x;}
        public static int Min(int x,int y){return System.Math.Min(x,y);}
        public static int Max(int x,int y){return System.Math.Max(x,y);}
    }
    namespace UI {class Image:Object {public Sprite sprite;public bool preserveAspect,enabled;}}
    namespace Rendering {
        class RequestData {
            public bool hasError;
            public RequestData GetData<T>(){return this;}
            public int Length=1024;
            public Color32[] ToArray(){return Test.Pixels();}
        }
        static class AsyncGPUReadback {
            public static System.Action<RequestData> done;
            public static void Request(RenderTexture t,int n,TextureFormat f,System.Action<RequestData> callback){
                if(done!=null)throw new System.Exception("overlap");
                done=callback;
            }
            public static void Complete(bool fail=false){
                var cb=done;done=null;cb(new RequestData{hasError=fail});
            }
        }
    }
}
class WeaponStation {
    public bool Cargo=false;
    public WeaponStation WeaponInfo {get{return this;}}
    public Sprite weaponIcon=new Sprite();
}
class Test {
    public static Color32[] Pixels(){
        var p=new Color32[1024];
        p[330]=new Color32(255,255,255,128);
        p[495]=new Color32(112,112,112,255);
        return p;
    }
    static void Check(bool ok){if(!ok)throw new System.Exception("Icon regression");}
    static void Main(){
        var w=new WeaponIcon();
        var a=new WeaponStation();var b=new WeaponStation();
        var img=new UnityEngine.UI.Image();
        var prev=RenderTexture.active=new RenderTexture();
        w.Refresh(img,a);w.Refresh(img,b);
        Check(!img.enabled && RenderTexture.live==1 && RenderTexture.active==prev);
        AsyncGPUReadback.Complete();
        Check(System.Threading.SpinWait.SpinUntil(()=>{w.Refresh(img,b);return AsyncGPUReadback.done!=null;},2000));
        Check(!img.enabled && Texture2D.reads==0);
        w.Refresh(img,a);
        var clean=img.sprite;
        Check(clean && clean!=a.weaponIcon && clean.rect.x==6 && clean.rect.width==14);
        Check(clean.texture.pixels[330].a==128 && clean.texture.pixels[495].a==200 && clean.texture.pixels[0].a==0);
        AsyncGPUReadback.Complete(true);
        w.Refresh(img,b);Check(img.sprite==b.weaponIcon);
        w.Refresh(img,a);Check(img.sprite==clean);
        w.Refresh(img,new WeaponStation());w.Dispose();AsyncGPUReadback.Complete();
        Check(RenderTexture.live==0 && clean.dead && !a.weaponIcon.dead);
        SystemInfo.supportsAsyncGPUReadback=false;
        w=new WeaponIcon();w.Refresh(img,a);
        Check(img.enabled && img.sprite.texture.pixels[495].a==200 && Texture2D.reads==1 && RenderTexture.live==0 && RenderTexture.active==prev);
        w.Dispose();
        System.Console.WriteLine("Weapon icons: async switching, crop, alpha, cache, failure, late disposal and sync fallback passed");
    }
}
