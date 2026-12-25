using UnityEngine;
using UnityEngine.UI;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // Sample the same compressed bytes with and without sRGB decoding.
    // Their weighted sum lifts shadows while preserving black and white.
    static class TerrainFilter
    {
        public static float Brightness=1f;
        static readonly TerrainPyramid normal=new TerrainPyramid(),lift=new TerrainPyramid();
        static Texture2D source,linear;
        static bool attempted;
        static float now,lastUse,lastDirect,lastFiltered,lastLift;
        static int directBytes;
        public static int RetainedKiB {get{return (directBytes+normal.Bytes+lift.Bytes)/1024;}}

        // Keep short page changes cheap, but free both pyramids and the
        // compressed copy if the pilot stays on other pages.
        public static void Trim(float time){
            now=time;
            if(ReferenceEquals(source,null))return;
            if(time-lastUse>=15){Release();return;}
            // Different screens can use different ranges. Age each resource
            // independently, using the most recent request across all views.
            if(time-lastFiltered>=15){
                normal.DropCache();
                lift.DropCache();
            }else if(time-lastLift>=15)lift.DropCache();
            if(linear && time-lastDirect>=15){
                Object.Destroy(linear);
                linear=null;
                directBytes=0;
                attempted=false;
            }
        }

        public static void Release(){
            normal.Release();
            lift.Release();
            if(linear)Object.Destroy(linear);
            source=linear=null;
            directBytes=0;
            attempted=false;
            lastDirect=lastFiltered=lastLift=now;
        }

        public static Texture Get(Texture2D input,float range){
            lastUse=now;
            if(source!=input){Release();source=input;}
            if(range>5)lastFiltered=now;
            return normal.Get(input,range);
        }

        public static Texture Lift(float range){
            if(!(Brightness>1))return null;
            if(range>5){
                lastLift=now;
                var cached=lift.Cached;
                if(cached)return cached;
            }
            if(!attempted){
                attempted=true;
                if(QualitySettings.activeColorSpace!=ColorSpace.Linear || !source.isDataSRGB ||
                   source.format!=TextureFormat.DXT1 || source.mipmapCount!=1 ||
                   (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.Basic)==0){
                    Debug.LogWarning("CNO Extensions: terrain tint fallback ("+QualitySettings.activeColorSpace+
                        ", "+source.format+", sRGB="+source.isDataSRGB+", mips="+source.mipmapCount+").");
                    return null;
                }
                try{
                    linear=new Texture2D(source.width,source.height,source.format,false,true);
                    linear.wrapMode=TextureWrapMode.Clamp;
                    linear.filterMode=FilterMode.Bilinear;
                    linear.Apply(false,true);
                    Graphics.CopyTexture(source,linear);
                    directBytes=source.width*source.height/2; // Stock DXT1, one level.
                    lastDirect=now;
                    Debug.Log("CNO Extensions: TSD gamma lift enabled for "+source.width+"x"+source.height);
                }catch(System.Exception ex){
                    if(linear)Object.Destroy(linear);
                    linear=null;
                    Debug.LogWarning("CNO Extensions: terrain tint fallback. "+ex.Message);
                }
            }
            if(!linear)return null;
            var result=lift.Get(linear,range);
            // A failed pyramid also uses the full texture at long range.
            if(result==linear)lastDirect=now;
            return result;
        }
    }

    sealed class TerrainPyramid
    {
        RenderTexture filtered;
        bool failed;
        public int Bytes {get;private set;}

        public RenderTexture Cached {get{return filtered && filtered.IsCreated()?filtered:null;}}

        public void DropCache(){
            if(filtered){
                filtered.Release();
                Object.Destroy(filtered);
            }
            filtered=null;
            Bytes=0;
        }

        public void Release(){
            DropCache();
            failed=false;
        }

        public Texture Get(Texture input,float range){
            // At 5 km the original supplies about one texel per FS-12 display
            // pixel at render scale 2. Keep that detail for close inspection.
            if(range<=5 || failed)return input;
            if(filtered && filtered.IsCreated())return filtered;
            var previous=RenderTexture.active;
            RenderTexture temp=null;
            try{
                // Halve in stages: a single bilinear 4:1 blit skips samples.
                Texture src=input;
                if(input.width>4096 || input.height>4096){
                    temp=RenderTexture.GetTemporary(input.width/2,input.height/2,0,RenderTextureFormat.ARGB32);
                    temp.filterMode=FilterMode.Bilinear;
                    Graphics.Blit(input,temp);
                    src=temp;
                }
                if(!filtered){
                    int divisor=src.width>2048 || src.height>2048?2:1;
                    filtered=new RenderTexture(src.width/divisor,src.height/divisor,0,RenderTextureFormat.ARGB32);
                    filtered.name="CNOX Terrain";
                    filtered.useMipMap=true;
                    filtered.autoGenerateMips=false;
                    filtered.wrapMode=TextureWrapMode.Clamp;
                    filtered.filterMode=FilterMode.Trilinear;
                }
                if(!filtered.Create())throw new System.InvalidOperationException("Terrain cache unavailable");
                Graphics.Blit(src,filtered);
                filtered.GenerateMips();
                Bytes=0;
                for(int w=filtered.width,h=filtered.height;;w=System.Math.Max(1,w/2),h=System.Math.Max(1,h/2)){
                    Bytes+=4*w*h;
                    if(w==1 && h==1)break;
                }
                return filtered;
            }catch(System.Exception ex){
                Release();
                failed=true;
                Debug.LogWarning("CNO Extensions: using direct terrain texture. "+ex.Message);
                return input;
            }finally{
                RenderTexture.active=previous;
                if(temp)RenderTexture.ReleaseTemporary(temp);
            }
        }
    }

    // Reset before the display pass on every LateUpdate, including frames
    // between instrument refreshes. Hidden maps need no position sample.
    sealed class MapPosition
    {
        Aircraft owner;
        float x,y,z;
        public void BeginFrame(){owner=null;}
        void Read(Aircraft ac){
            if(ReferenceEquals(owner,ac))return;
            var pos=ac.GlobalPosition();
            x=pos.x;y=pos.y;z=pos.z;
            owner=ac;
        }
        public float Altitude(Aircraft ac){Read(ac);return y;}
        public Vector2 Offset(Aircraft ac,float pixelsPerMetre){
            Read(ac);
            return new Vector2(-x*pixelsPerMetre,-z*pixelsPerMetre);
        }
    }

    sealed class TerrainDetail
    {
        readonly Image original;
        RawImage detail,shadows;
        float applied;
        bool blended;
        bool substituted;

        public TerrainDetail(Image terrain){original=terrain;}

        public void Refresh(float range=40){
            if(!original || !original.gameObject.activeInHierarchy)return;
            var level=LevelInfo.i;
            var map=level?level.LoadedMapSettings:null;
            var sprite=map?map.MapImage:null;
            Display(sprite?sprite.texture:null,range);
        }

        void Display(Texture2D source,float range){
            if(!source || (!substituted && !original.enabled)){
                Restore();
                return;
            }
            if(!detail){
                var rect=G.Stretch("CNOX_TerrainDetail",original.transform,0);
                detail=rect.gameObject.AddComponent<RawImage>();
                applied=0;
                detail.raycastTarget=false;
            }
            var texture=TerrainFilter.Get(source,range);
            if(detail.texture!=texture)detail.texture=texture;
            var lift=TerrainFilter.Lift(range);
            if(lift){
                if(!shadows){
                    shadows=G.Stretch("CNOX_TerrainLift",original.transform,0).gameObject.AddComponent<RawImage>();
                    shadows.raycastTarget=false;
                    applied=0;
                }
                if(shadows.texture!=lift)shadows.texture=lift;
                if(!shadows.enabled)shadows.enabled=true;
            }else if(shadows && shadows.enabled)shadows.enabled=false;
            float brightness=TerrainFilter.Brightness;
            if(applied!=brightness || blended!=(lift!=null)){
                applied=brightness;
                blended=lift!=null;
                // sRGB 0.5 decodes to 0.214041. Account for source-over
                // blending so total opacity stays at 222/255.
                float weight=blended?(brightness-1)*.214041f/(.5f-.214041f):0;
                float alpha=222f/255;
                if(blended)shadows.color=new Color32(54,199,123,(byte)(222*weight+.5f));
                float gain=blended?1:System.Math.Min(1.28f,brightness);
                detail.color=new Color32((byte)(54*gain),(byte)(199*gain),(byte)(123*gain),
                    (byte)(222*(1-weight)/(1-alpha*weight)+.5f));
            }
            if(!detail.enabled)detail.enabled=true;
            if(original.enabled)original.enabled=false;
            substituted=true;
        }

        // Native FrameTick already rotates the parent. Match that cadence for
        // translation without touching sensors, tracks, zoom or map dimensions.
        public void Move(Aircraft ac,MapPosition position,float pixelsPerMetre){
            if(!substituted || !original || !original.gameObject.activeInHierarchy || !ac)return;
            var offset=position.Offset(ac,pixelsPerMetre);
            var rect=original.rectTransform;
            if(rect.anchoredPosition!=offset)rect.anchoredPosition=offset;
        }

        void Restore(){
            if(shadows && shadows.enabled)shadows.enabled=false;
            if(detail && detail.enabled)detail.enabled=false;
            if(substituted && original)original.enabled=true;
            substituted=false;
        }

        public void Dispose(){
            Restore();
            if(detail)Object.Destroy(detail.gameObject);
            if(shadows)Object.Destroy(shadows.gameObject);
            shadows=null;
            detail=null;
        }
    }
}
