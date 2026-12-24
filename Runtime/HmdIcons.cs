using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using TMPro;

namespace CnoExtensions
{
    // The physical indicator caches its sprite until the selected station
    // changes. Restore its exact texture and UVs even when it hasn't refreshed.
    sealed class HmdIcons
    {
        struct Native { public Texture Map; public Vector4 UV; public MaterialPropertyBlock Initial; }
        readonly Dictionary<MeshRenderer,Native> saved=new Dictionary<MeshRenderer,Native>();
        struct OriginalText { public HorizontalAlignmentOptions Alignment; public float X; }
        readonly Dictionary<TextMeshPro,OriginalText> labels=new Dictionary<TextMeshPro,OriginalText>();

        void Center(TextMeshPro text,MeshRenderer image){
            var rect=text.rectTransform;
            if(!labels.ContainsKey(text))
                labels[text]=new OriginalText{Alignment=text.horizontalAlignment,X=rect.anchoredPosition.x};
            text.horizontalAlignment=HorizontalAlignmentOptions.Center;
            // Both native fields pivot at the right edge. Align the actual
            // text area with the icon, preserving its baseline and depth.
            var margin=text.margin;
            var center=rect.rect.center;
            center.x+=(margin.x-margin.z)*.5f;
            float dx=rect.parent.InverseTransformVector(image.transform.position-rect.TransformPoint(center)).x;
            if(Mathf.Abs(dx)>.0001f)rect.anchoredPosition+=Vector2.right*dx;
        }

        void RestoreText(TextMeshPro text){
            OriginalText prior;
            if(!text || !labels.TryGetValue(text,out prior))return;
            text.horizontalAlignment=prior.Alignment;
            var rect=text.rectTransform;
            rect.anchoredPosition=new Vector2(prior.X,rect.anchoredPosition.y);
        }
        MaterialPropertyBlock block;
        Texture2D atlas;
        int map,uv;
        public bool Failed;

        static int Tile(string label){
            switch(label){
                case "FLARE":return 0;
                case "CHAFF":return 1;
                case "JAMMER":case "ECM":return 2;
                case "DECOY":case "XMIT":return 3;
                default:return -1;
            }
        }

        void Load(){
            block=new MaterialPropertyBlock();
            map=Shader.PropertyToID("_BaseMap");
            uv=Shader.PropertyToID("_BaseMap_ST");
            using(var stream=typeof(HmdIcons).Assembly.GetManifestResourceStream("HmdIcons.png"))
            using(var reader=new BinaryReader(stream)){
                atlas=new Texture2D(2,2,TextureFormat.RGBA32,true);
                if(!ImageConversion.LoadImage(atlas,reader.ReadBytes((int)stream.Length),true) ||
                   atlas.width!=1024 || atlas.height!=256)throw new InvalidDataException("Invalid HMD icon sheet");
                atlas.wrapMode=TextureWrapMode.Clamp;
                atlas.filterMode=FilterMode.Trilinear;
            }
        }

        public void Apply(MeshRenderer image,TextMeshPro name,TextMeshPro ammo){
            if(!image || !image.enabled || Failed)return;
            int tile=Tile(name.text);
            if(tile<0){
                Restore(image);saved.Remove(image);
                RestoreText(name);RestoreText(ammo);
                labels.Remove(name);labels.Remove(ammo);return;
            }
            if(!atlas)Load();
            Center(name,image);Center(ammo,image);
            image.GetPropertyBlock(block);
            Texture current=block.GetTexture(map);
            Vector4 rect=block.GetVector(uv);
            Vector4 next=new Vector4(.25f,1,tile*.25f,0);
            if(current!=atlas){
                var prior=new Native{Map=current,UV=rect};
                // At spawn the renderer can still use the material's default
                // texture. Preserve the lack of a per-renderer map override.
                if(!current){
                    prior.Initial=new MaterialPropertyBlock();
                    image.GetPropertyBlock(prior.Initial);
                }
                saved[image]=prior;
            }else if(rect==next)return;
            block.SetTexture(map,atlas);
            block.SetVector(uv,next);
            image.SetPropertyBlock(block);
        }

        void Restore(MeshRenderer image){
            Native prior;
            if(!image || !saved.TryGetValue(image,out prior))return;
            image.GetPropertyBlock(block);
            if(block.GetTexture(map)!=atlas)return;
            if(prior.Initial!=null){image.SetPropertyBlock(prior.Initial);return;}
            if(!prior.Map)return;
            block.SetTexture(map,prior.Map);
            block.SetVector(uv,prior.UV);
            image.SetPropertyBlock(block);
        }
        public void Reset(){
            foreach(var text in labels.Keys)RestoreText(text);
            labels.Clear();
            foreach(var image in saved.Keys)Restore(image);
            saved.Clear();
        }
        public void Release(){
            Reset();
            if(atlas)UnityEngine.Object.Destroy(atlas);
            atlas=null;block=null;Failed=false;
        }
    }
}
