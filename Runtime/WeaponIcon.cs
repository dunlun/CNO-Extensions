using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace CnoExtensions
{
    internal sealed class WeaponIcon
    {
        // Keep the native HUD sprites untouched. Read each selected icon once,
        // at its source resolution, including textures marked non-readable.
        readonly Dictionary<Sprite,Sprite> copies=new Dictionary<Sprite,Sprite>();

        // One request per display. Only managed pixels cross to the worker.
        sealed class Conversion
        {
            public Color32[] pixels;
            public int w,h,left,right=-1,bottom,top=-1;
            public bool Convert(){
                left=w;bottom=h;
                for(int i=0;i<pixels.Length;i++){
                    Color32 c=pixels[i];
                    int light=(c.r+2*c.g+c.b)/4;
                    int alpha=System.Math.Min(255,System.Math.Max(0,(light-12)*2))*c.a/255;
                    pixels[i]=new Color32(255,255,255,(byte)alpha);
                    if(alpha<48)continue;
                    int x=i%w,y=i/w;
                    if(x<left)left=x;if(x>right)right=x;
                    if(y<bottom)bottom=y;if(y>top)top=y;
                }
                return right>left && top>bottom;
            }
            public Sprite Upload(){
                var crop=Rect.MinMaxRect(Mathf.Max(0,left-4),Mathf.Max(0,bottom-4),
                    Mathf.Min(w,right+5),Mathf.Min(h,top+5));
                var copy=new Texture2D(w,h,TextureFormat.RGBA32,true);
                try{
                    copy.SetPixels32(pixels);
                    copy.wrapMode=TextureWrapMode.Clamp;
                    copy.filterMode=FilterMode.Trilinear;
                    copy.mipMapBias=-.35f;
                    copy.Apply(true,true);
                    var result=Sprite.Create(copy,crop,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                    if(result)copy=null;
                    return result;
                }finally{if(copy)Object.Destroy(copy);}
            }
        }
        Sprite pending;
        Conversion conversion;
        Task<bool> worker;
        bool disposed;

        void Prepare(Sprite source)
        {
            var texture=source.texture;
            if(!texture || source.packed)return;
            Rect rect=source.rect;
            int w=Mathf.RoundToInt(rect.width),h=Mathf.RoundToInt(rect.height);
            if(w<2 || h<2 || w>2048 || h>2048)return;
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            bool queued=false;
            try{
                Graphics.Blit(texture,target,new Vector2(rect.width/texture.width,rect.height/texture.height),
                    new Vector2(rect.x/texture.width,rect.y/texture.height));
                if(SystemInfo.supportsAsyncGPUReadback){
                    pending=source;
                    AsyncGPUReadback.Request(target,0,TextureFormat.RGBA32,request=>{
                        try{
                            if(disposed || request.hasError || !source){pending=null;return;}
                            var data=request.GetData<Color32>();
                            if(data.Length!=w*h){pending=null;return;}
                            conversion=new Conversion{pixels=data.ToArray(),w=w,h=h};
                            worker=Task.Run(new System.Func<bool>(conversion.Convert));
                        }catch(System.Exception ex){Fail(ex);}
                        finally{RenderTexture.ReleaseTemporary(target);}
                    });
                    queued=true;
                    return;
                }
                RenderTexture.active=target;
                var read=new Texture2D(w,h,TextureFormat.RGBA32,false);
                try{
                    read.ReadPixels(new Rect(0,0,w,h),0,0,false);
                    var job=new Conversion{pixels=read.GetPixels32(),w=w,h=h};
                    if(job.Convert())copies[source]=job.Upload();
                }finally{Object.Destroy(read);}
            }finally{
                RenderTexture.active=previous;
                if(!queued)RenderTexture.ReleaseTemporary(target);
            }
        }

        void Fail(System.Exception ex){
            pending=null;worker=null;conversion=null;
            Debug.LogWarning("CNO Extensions: keeping original weapon icon: "+ex.Message);
        }

        public void Refresh(Image image, WeaponStation station)
        {
            if (!image || disposed) return;
            if(worker!=null && worker.IsCompleted){
                try{
                    if(worker.Result && pending)copies[pending]=conversion.Upload();
                    pending=null;worker=null;conversion=null;
                }catch(System.Exception ex){Fail(ex);}
            }
            Sprite sprite = station == null || station.Cargo || station.WeaponInfo == null
                ? null : station.WeaponInfo.weaponIcon;
            if(sprite){
                Sprite clean;
                if(!copies.TryGetValue(sprite,out clean) && ReferenceEquals(pending,null)){
                    copies.Add(sprite,null);
                    try{Prepare(sprite);clean=copies[sprite];}
                    catch(System.Exception ex){Fail(ex);}
                }
                if(clean)sprite=clean;
                else if(sprite==pending || !copies.ContainsKey(sprite))sprite=null;
            }
            if (image.sprite != sprite) image.sprite = sprite;
            image.preserveAspect = true;
            image.enabled = sprite != null;
        }

        public void Dispose()
        {
            disposed=true;pending=null;worker=null;conversion=null;
            foreach(var sprite in copies.Values)if(sprite){
                Object.Destroy(sprite.texture);
                Object.Destroy(sprite);
            }
            copies.Clear();
        }
    }
}
