using UnityEngine;
using UnityEngine.UI;

namespace CnoExtensions
{
    // Screen-space overlay geometry bypasses the camera's anti-aliasing pass.
    // A one-pixel alpha ramp straddles the ideal edge at any display scale.
    static class HmdStroke
    {
        static void Face(VertexHelper mesh,int a,int b,int c,int d){
            mesh.AddTriangle(a,b,c);
            mesh.AddTriangle(a,c,d);
        }

        public static void Emit(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 d,
                                Color32 color,float pixel,byte caps){
            Vector2 across=a-d,along=b-a;
            float width=across.magnitude,length=along.magnitude;
            if(width<.0001f || length<.0001f)return;
            Vector2 side=across*(.5f*Mathf.Min(.99f,pixel/width));
            Vector2 end=along*(.5f*Mathf.Min(.99f,pixel/length));
            // A split in the middle of a stroke changes opacity, not coverage.
            Vector2 left=(caps&1)!=0?end:Vector2.zero;
            Vector2 right=(caps&2)!=0?end:Vector2.zero;
            Vector2 c=b-across;
            int n=mesh.currentVertCount;
            mesh.AddVert(a-side+left,color,Vector2.zero);
            mesh.AddVert(b-side-right,color,Vector2.zero);
            mesh.AddVert(c+side-right,color,Vector2.zero);
            mesh.AddVert(d+side+left,color,Vector2.zero);
            color.a=0;
            mesh.AddVert(a+side-left,color,Vector2.zero);
            mesh.AddVert(b+side+right,color,Vector2.zero);
            mesh.AddVert(c-side+right,color,Vector2.zero);
            mesh.AddVert(d-side-left,color,Vector2.zero);
            Face(mesh,n,n+1,n+2,n+3);
            Face(mesh,n+4,n+5,n+1,n);
            Face(mesh,n+6,n+7,n+3,n+2);
            if((caps&1)!=0)Face(mesh,n+7,n+4,n,n+3);
            if((caps&2)!=0)Face(mesh,n+5,n+6,n+2,n+1);
        }
    }
}
