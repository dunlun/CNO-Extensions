using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using CnoEvil.Components;
using CnoEvil.Config;
using G=CnoEvil.Core.PortalMFDGraphics;
using Obj=UnityEngine.Object;

namespace CnoExtensions
{
    // Both seats sample one texture. Split only the right glass triangles into a
    // separate material on a temporary mesh. No change to the pilot's slot or UVs.
    sealed class Copilot:IDisposable
    {
        MeshFilter filter;
        Renderer screen;
        Mesh original,copy;
        Material[] materials;
        Material extra;
        GameObject rig;
        RenderTexture target;
        CopilotRender render;
        PortalPage page;
        Instruments overlay;
        public Transform DisplayRoot { get { return rig ? rig.transform : null; } }
        bool applied,ready;
        public Instruments Overlay {get{return overlay;}}

        static void Require(bool ok,string detail){if(!ok)throw new InvalidOperationException(detail);}

        public void Attach(TacScreenPortalMFD host,int model,bool wide,bool detail)
        {
            screen=Fleet.Field(host,"_screenRenderer") as Renderer;
            filter=screen?screen.GetComponent<MeshFilter>():null;
            Require(filter && filter.sharedMesh,"no cockpit mesh");
            original=filter.sharedMesh;
            materials=screen.sharedMaterials;
            Require(original.subMeshCount==materials.Length && original.vertexCount<65536,"unsupported submeshes");
            Texture texture;Rect uv;float turn,aspect;
            Require(host.TryGetSlotView(CnoEvilConfig.HMDPortalSlot.Left,out texture,out uv,out turn,out aspect)
                && Mathf.Abs(turn)<1 && uv.width>.45f && uv.width<.61f && uv.height>.60f && uv.height<.8f,
                "unexpected main slot on "+Fleet.Names[model]);
            int sm=-1;
            for(int i=0;i<materials.Length;i++)
                if(materials[i] && materials[i].HasProperty("_EmissionMap") && materials[i].GetTexture("_EmissionMap")==texture){
                    Require(sm<0,"ambiguous emissive material");sm=i;
                }
            Require(sm>=0,"screen texture was not identified");
            CopyGeometry(original,out copy);
            SplitGlass(sm,uv,host.Aircraft);
            CreatePage(host,uv,model,wide,detail);
            extra=new Material(materials[sm]);
            foreach(int key in extra.GetTexturePropertyNameIDs())if(extra.GetTexture(key)==texture)extra.SetTexture(key,target);
            var combined=new Material[materials.Length+1];
            materials.CopyTo(combined,0);combined[materials.Length]=extra;
            applied=true;
            filter.sharedMesh=copy;
            screen.sharedMaterials=combined;
        }

        internal static void CopyGeometry(Mesh original,out Mesh copy)
        {
            if(original.isReadable){copy=Obj.Instantiate(original);return;}
            // Some shipped cockpit meshes have discarded their CPU copy.
            copy=new Mesh();
            copy.SetVertexBufferParams(original.vertexCount,original.GetVertexAttributes());
            for(int s=0;s<original.vertexBufferCount;s++){
                var bytes=new byte[original.GetVertexBufferStride(s)*original.vertexCount];
                using(var buffer=original.GetVertexBuffer(s))buffer.GetData(bytes);
                copy.SetVertexBufferData(bytes,0,0,bytes.Length,s,MeshUpdateFlags.DontRecalculateBounds);
            }
            bool wide=original.indexFormat==IndexFormat.UInt32;
            byte[] raw;
            using(var buffer=original.GetIndexBuffer()){
                raw=new byte[buffer.stride*buffer.count];buffer.GetData(raw);
            }
            copy.indexFormat=original.indexFormat;
            copy.subMeshCount=original.subMeshCount;
            for(int i=0;i<original.subMeshCount;i++){
                var d=original.GetSubMesh(i);
                Require(d.topology==MeshTopology.Triangles,"non-triangular display");
                var indices=new int[d.indexCount];
                for(int j=0;j<indices.Length;j++){
                    int k=d.indexStart+j;
                    indices[j]=d.baseVertex+(wide?BitConverter.ToInt32(raw,4*k):BitConverter.ToUInt16(raw,2*k));
                    Require(indices[j]>=0 && indices[j]<original.vertexCount,"invalid display indices");
                }
                copy.SetTriangles(indices,i,false);
            }
            copy.bounds=original.bounds;
        }

        void SplitGlass(int sm,Rect uv,Aircraft ac)
        {
            var vertices=copy.vertices;
            var map=copy.uv;
            var triangles=copy.GetTriangles(sm);
            var keep=new List<int>();var right=new List<int>();
            var box=Rect.MinMaxRect(uv.xMin-.012f,uv.yMin-.012f,uv.xMax+.012f,uv.yMax+.012f);
            float leftArea=0,rightArea=0;
            for(int i=0;i<triangles.Length;i+=3){
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                var dest=keep;
                if(box.Contains(map[a])&&box.Contains(map[b])&&box.Contains(map[c])){
                    Vector2 d=map[b]-map[a],e=map[c]-map[a];
                    float area=Mathf.Abs(d.x*e.y-d.y*e.x)*.5f;
                    Vector3 center=(vertices[a]+vertices[b]+vertices[c])/3;
                    float x=ac.transform.InverseTransformPoint(filter.transform.TransformPoint(center)).x;
                    if(x>.03f){dest=right;rightArea+=area;}
                    if(x<-.03f)leftArea+=area;
                }
                dest.Add(a);dest.Add(b);dest.Add(c);
            }
            float expected=uv.width*uv.height;
            Require(Mathf.Abs(leftArea/expected-1)<.09f && Mathf.Abs(rightArea/expected-1)<.09f,
                "could not isolate paired glass (UV areas "+leftArea+", "+rightArea+")");
            copy.subMeshCount=materials.Length+1;
            copy.SetTriangles(keep.ToArray(),sm,false);
            copy.SetTriangles(right.ToArray(),materials.Length,false);
            copy.bounds=original.bounds;
        }

        void CreatePage(TacScreenPortalMFD host,Rect uv,int model,bool wide,bool detail)
        {
            target=new RenderTexture(1024,512,24,RenderTextureFormat.ARGB32);
            target.name="CNOX_Copilot";target.wrapMode=TextureWrapMode.Clamp;
            Require(target.Create(),"copilot texture unavailable");
            rig=new GameObject("CNOX_Copilot");
            rig.layer=host.CanvasLayer;
            rig.transform.position=new Vector3(0,-1200000,0);
            var camera=rig.AddComponent<Camera>();
            camera.enabled=false;
            camera.targetTexture=target;camera.depth=-100;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            camera.orthographic=true;camera.orthographicSize=1000;
            camera.nearClipPlane=1;camera.farClipPlane=200;
            camera.allowHDR=camera.allowMSAA=camera.useOcclusionCulling=false;
            camera.cullingMask=1<<rig.layer;
            var go=new GameObject("Canvas",typeof(RectTransform));go.layer=rig.layer;
            go.transform.SetParent(rig.transform,false);
            var canvas=go.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=100;
            float scale=uv.height*512/300,width=uv.width*1024/scale;
            var area=G.At("Glass",go.transform,uv.center,Vector2.zero,new Vector2(width,300));
            area.localScale=new Vector3(scale,scale,1);
            var id=model==9?CnoEvilConfig.PortalMFDPage.TSD:CnoEvilConfig.PortalMFDPage.RWR;
            page=host.CreateHmdPage(id,area,width-4,296);
            Require(page!=null,"copilot page unavailable");
            page.SetVisible(true);page.OnShow();
            G.Chip("Title",area,new Vector2(0,1),new Vector2(30,-14),new Vector2(46,15),
                id.ToString(),9.5f,G.ChipGreenBg,G.MidGreen,G.PhosphorGreen,host.Font);
            overlay=new Instruments(host,page,model,wide,detail);
            render=new CopilotRender(camera,target);
        }
        public void Frame(){render.Frame();}
        public bool Refresh(Aircraft ac,FlightSample sample,bool frames,bool limit){
            Require(filter && filter.sharedMesh==copy && rig && overlay.Valid,"copilot screen changed");
            page.Tick(Time.time);page.FrameTick();overlay.Refresh(ac,sample,frames);
            if(page is PortalPageTsd)overlay.MoveTerrain(ac,sample.Position);
            render.Request(limit);
            bool first=!ready;ready=true;return first;
        }
        public void Dispose(){
            if(applied){
                if(filter && filter.sharedMesh==copy)filter.sharedMesh=original;
                if(screen){
                    var current=screen.sharedMaterials;
                    if(current.Length==materials.Length+1 && current[materials.Length]==extra){
                        Array.Resize(ref current,materials.Length);screen.sharedMaterials=current;
                    }
                }
                applied=false;
            }
            if(rig)rig.SetActive(false);
            if(overlay!=null)overlay.Dispose();
            if(page!=null)page.Dispose();
            if(rig)Obj.Destroy(rig);
            if(extra)Obj.Destroy(extra);
            if(copy)Obj.Destroy(copy);
            if(target){target.Release();Obj.Destroy(target);}
        }
    }
}
