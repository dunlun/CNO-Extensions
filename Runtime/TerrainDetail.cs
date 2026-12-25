using UnityEngine;
using UnityEngine.UI;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // One filtered texture shared by all pages for the current flight. The
    // three stock map sprites each cover their entire grayscale texture.
    static class TerrainFilter
    {
        static Texture source;
        static RenderTexture filtered;
        static bool failed;

        public static void Release(){
            if(filtered){
                filtered.Release();
                Object.Destroy(filtered);
            }
            filtered=null;
            source=null;
            failed=false;
        }

        public static Texture Get(Texture input,float range){
            if(source!=input){Release();source=input;}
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
                return filtered;
            }catch(System.Exception ex){
                Release();
                source=input;
                failed=true;
                Debug.LogWarning("CNO Extensions: using direct terrain texture. "+ex.Message);
                return input;
            }finally{
                RenderTexture.active=previous;
                if(temp)RenderTexture.ReleaseTemporary(temp);
            }
        }
    }

    sealed class TerrainDetail
    {
        readonly Image original;
        RawImage detail;
        bool substituted;

        public TerrainDetail(Image terrain){original=terrain;}

        public void Refresh(float range=40){
            if(!original || !original.gameObject.activeInHierarchy)return;
            var level=LevelInfo.i;
            var map=level?level.LoadedMapSettings:null;
            Display(map?map.MapImage:null,range);
        }

        void Display(Sprite source,float range){
            if(!source || !source.texture || (!substituted && !original.enabled)){
                Restore();
                return;
            }
            if(!detail){
                var rect=G.Stretch("CNOX_TerrainDetail",original.transform,0);
                detail=rect.gameObject.AddComponent<RawImage>();
                detail.color=new Color32(54,199,123,222);
                detail.raycastTarget=false;
            }
            var texture=TerrainFilter.Get(source.texture,range);
            if(detail.texture!=texture)detail.texture=texture;
            if(!detail.enabled)detail.enabled=true;
            if(original.enabled)original.enabled=false;
            substituted=true;
        }

        // Native FrameTick already rotates the parent. Match that cadence for
        // translation without touching sensors, tracks, zoom or map dimensions.
        public void Move(Aircraft ac,float pixelsPerMetre){
            if(!substituted || !original || !original.gameObject.activeInHierarchy || !ac)return;
            var pos=ac.GlobalPosition();
            var offset=new Vector2(-pos.x*pixelsPerMetre,-pos.z*pixelsPerMetre);
            var rect=original.rectTransform;
            if(rect.anchoredPosition!=offset)rect.anchoredPosition=offset;
        }

        void Restore(){
            if(detail && detail.enabled)detail.enabled=false;
            if(substituted && original)original.enabled=true;
            substituted=false;
        }

        public void Dispose(){
            Restore();
            if(detail)Object.Destroy(detail.gameObject);
            detail=null;
        }
    }
}
