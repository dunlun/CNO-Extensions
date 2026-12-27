using System;
using UnityEngine;
using CnoEvil.Components;
using Obj=UnityEngine.Object;

namespace CnoExtensions
{
    // AB-4: the original top strip has four separate quads and a blank extension
    // sharing vertices with its border. Reuse the four quads across the entire
    // interior; leave the border, lower displays and their materials in place.
    sealed class StripGlass:IDisposable
    {
        MeshFilter filter;
        Mesh original,copy;
        Transform lamp;
        Vector3 lampScale;
        public bool Valid {get{return filter && copy && filter.sharedMesh==copy;}}

        static void Check(bool ok){
            if(!ok)throw new InvalidOperationException("unrecognized AB-4 weapons glass");
        }

        public void Attach(TacScreenPortalMFD host,Transform canvas){
            var renderer=Fleet.Field(host,"_screenRenderer") as Renderer;
            filter=renderer?renderer.GetComponent<MeshFilter>():null;
            Check(filter && filter.sharedMesh);
            original=filter.sharedMesh;
            Check(original.vertexCount==117 && original.subMeshCount==1);
            Copilot.CopyGeometry(original,out copy);
            var vertices=copy.vertices;
            var uv=copy.uv;
            var indices=Remap(vertices,uv,copy.GetTriangles(0));
            copy.vertices=vertices;
            copy.uv=uv;
            copy.SetTriangles(indices,0,false);
            copy.bounds=original.bounds;
            copy.name="CNOX_AlkyonGlass";
            lamp=canvas.Find("missileThreatLight");
            if(lamp){
                lampScale=lamp.localScale;
                lamp.localScale=Vector3.zero;
            }
            filter.sharedMesh=copy;
        }

        public void Dispose(){
            if(filter && copy && filter.sharedMesh==copy)filter.sharedMesh=original;
            if(lamp && lamp.localScale==Vector3.zero)lamp.localScale=lampScale;
            if(copy)Obj.Destroy(copy);
            lamp=null;copy=null;
        }

        // The texture is the same 1024 x 512 cockpit canvas. Positions below
        // are atlas pixels, with the origin at the lower left. Leave gutters
        // around all tiles, including the frame's constant sample (958,175).
        static Vector2 UV(float x,float y){return new Vector2(x/1024,y/512);}
        static void Tile(Vector3[] v,Vector2[] uv,int i,float left,float right,
                         float u,float y,float width){
            for(int j=0;j<4;j++){
                bool end=j==1 || j==2;
                v[i+j].x=end?right:left;
                uv[i+j]=UV(end?u+width:u,j<2?y+50:y);
            }
        }

        internal static int[] Remap(Vector3[] v,Vector2[] uv,int[] triangles){
            Check(v.Length==117 && uv.Length==117 && triangles.Length==84*3);
            // These indices are local to the calibrated fastBomber1 mesh.
            // Reject a changed topology before touching any shared vertices.
            int[] blank={54,55,56,54,57,55};
            for(int i=0;i<6;i++)Check(triangles[96+i]==blank[i]);
            int[] quad={0,1,2,0,2,3};
            for(int i=0;i<triangles.Length;i++){
                int n=triangles[i];
                if(i>=150 && i<174)Check(n==75+4*((i-150)/6)+quad[i%6]);
                else Check(n<75 || n>90);
                Check((n>=46 && n<=53)==(i>=84 && i<96));
            }
            float left=v[75].x,right=v[57].x;
            Check(Math.Abs(left+.20691f)<.0002f && Math.Abs(right-.20691f)<.0002f);
            for(int i=75;i<=90;i++){
                bool top=(i-75)%4<2;
                Check(Math.Abs(v[i].y-(top?.12521f:.09741f))<.0002f &&
                      Math.Abs(v[i].z-(top?.59161f:.58797f))<.0002f);
            }
            float step=(right-left)/1026;
            float nameEnd=left+218*step,iconEnd=nameEnd+242*step,qtyEnd=iconEnd+139*step;
            Tile(v,uv,75,left,nameEnd,812,67,121);
            Tile(v,uv,79,nameEnd,iconEnd,812,14,139);
            Tile(v,uv,83,iconEnd,qtyEnd,937,67,77);
            Tile(v,uv,87,qtyEnd,right,812,120,202);
            // Reflect the same three strokes into the two sloping end caps.
            for(int i=46;i<=53;i++){
                float x=(.24208f-Math.Abs(v[i].x))/.03256f;
                float y=(v[i].y-.09482f)/.03298f;
                Check(x>-.01f && x<1.01f && y>-.01f && y<1.01f);
                uv[i]=UV(961+x*49,14+y*50);
            }
            var result=new int[triangles.Length-6];
            Array.Copy(triangles,result,96);
            Array.Copy(triangles,102,result,96,result.Length-96);
            return result;
        }
    }
}
