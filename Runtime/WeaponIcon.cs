using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace CnoExtensions
{
    internal sealed class WeaponIcon
    {
        // Keep the native HUD sprites untouched. Read each selected icon once,
        // at its source resolution, including textures marked non-readable.
        readonly Dictionary<Sprite,Sprite> copies=new Dictionary<Sprite,Sprite>();

        static Sprite Prepare(Sprite source)
        {
            var texture=source.texture;
            if(!texture || source.packed)return null;
            Rect rect=source.rect;
            int w=Mathf.RoundToInt(rect.width),h=Mathf.RoundToInt(rect.height);
            if(w<2 || h<2 || w>2048 || h>2048)return null;
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D copy=null;
            try{
                Graphics.Blit(texture,target,new Vector2(rect.width/texture.width,rect.height/texture.height),
                    new Vector2(rect.x/texture.width,rect.y/texture.height));
                RenderTexture.active=target;
                copy=new Texture2D(w,h,TextureFormat.RGBA32,true);
                copy.ReadPixels(new Rect(0,0,w,h),0,0,false);
                var pixels=copy.GetPixels32();
                int left=w,right=-1,bottom=h,top=-1;
                for(int i=0;i<pixels.Length;i++){
                    Color32 c=pixels[i];
                    // Convert the monochrome line art to coverage. White RGB
                    // under transparent texels avoids dark fringes in mipmaps.
                    int light=(c.r+2*c.g+c.b)/4;
                    int alpha=Mathf.Clamp((light-12)*2,0,255)*c.a/255;
                    pixels[i]=new Color32(255,255,255,(byte)alpha);
                    if(alpha<48)continue;
                    int x=i%w,y=i/w;
                    left=Mathf.Min(left,x);right=Mathf.Max(right,x);
                    bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);
                }
                if(right<=left || top<=bottom)return null;
                var crop=Rect.MinMaxRect(Mathf.Max(0,left-4),Mathf.Max(0,bottom-4),
                    Mathf.Min(w,right+5),Mathf.Min(h,top+5));
                copy.SetPixels32(pixels);
                copy.wrapMode=TextureWrapMode.Clamp;
                copy.filterMode=FilterMode.Trilinear;
                copy.mipMapBias=-.35f;
                copy.Apply(true,true);
                var result=Sprite.Create(copy,crop,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                if(result)copy=null;
                return result;
            }finally{
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                if(copy)Object.Destroy(copy);
            }
        }

        public void Refresh(Image image, WeaponStation station)
        {
            if (!image) return;
            Sprite sprite = station == null || station.Cargo || station.WeaponInfo == null
                ? null : station.WeaponInfo.weaponIcon;
            if(sprite){
                Sprite clean;
                if(!copies.TryGetValue(sprite,out clean)){
                    try{clean=Prepare(sprite);}
                    catch(System.Exception ex){
                        Debug.LogWarning("CNO Extensions: keeping original weapon icon: "+ex.Message);
                        clean=null;
                    }
                    copies.Add(sprite,clean);
                }
                if(clean)sprite=clean;
            }
            if (image.sprite != sprite) image.sprite = sprite;
            image.preserveAspect = true;
            image.enabled = sprite != null;
        }

        public void Dispose()
        {
            foreach(var sprite in copies.Values)if(sprite){
                Object.Destroy(sprite.texture);
                Object.Destroy(sprite);
            }
            copies.Clear();
        }
    }
}
