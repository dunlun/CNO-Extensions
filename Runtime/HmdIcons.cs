using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CnoExtensions
{
    // The physical indicator caches its sprite until the selected station
    // changes. Restore its exact texture and UVs even when it hasn't refreshed.
    sealed class HmdIcons
    {
        struct Native { public Texture Map; public Vector4 UV; }
        readonly Dictionary<MeshRenderer,Native> saved=new Dictionary<MeshRenderer,Native>();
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

        public void Apply(MeshRenderer image,string label){
            if(!image || !image.enabled || Failed)return;
            int tile=Tile(label);
            if(tile<0){Restore(image);saved.Remove(image);return;}
            if(!atlas)Load();
            image.GetPropertyBlock(block);
            Texture current=block.GetTexture(map);
            Vector4 rect=block.GetVector(uv);
            Vector4 next=new Vector4(.25f,1,tile*.25f,0);
            if(current!=atlas){
                if(!current)return;
                saved[image]=new Native{Map=current,UV=rect};
            }else if(rect==next)return;
            block.SetTexture(map,atlas);
            block.SetVector(uv,next);
            image.SetPropertyBlock(block);
        }

        void Restore(MeshRenderer image){
            Native prior;
            if(!image || !saved.TryGetValue(image,out prior) || !prior.Map)return;
            image.GetPropertyBlock(block);
            if(block.GetTexture(map)!=atlas)return;
            block.SetTexture(map,prior.Map);
            block.SetVector(uv,prior.UV);
            image.SetPropertyBlock(block);
        }
        public void Reset(){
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
