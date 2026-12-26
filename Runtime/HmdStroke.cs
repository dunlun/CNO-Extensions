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

        static Vector2 Miter(Vector2 before,Vector2 after,float halfPixel){
            var sum=before+after;
            return new Vector2(-sum.y,sum.x)*(halfPixel/(1+Vector2.Dot(before,after)));
        }
        public static void Tip(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 ink,float pixel){
            // Clockwise, with the concave notch at C. Fade only the outside
            // contour, leaving the shared tip-to-notch edge fully opaque.
            Vector2 ab=(b-a).normalized,bc=(c-b).normalized,cd=(d-c).normalized,da=(a-d).normalized;
            float h=Mathf.Min(pixel*.5f,1.25f);
            Vector2 u=Miter(da,ab,h),v=Miter(ab,bc,h),w=Miter(bc,cd,h),z=Miter(cd,da,h);
            int n=mesh.currentVertCount;
            mesh.AddVert(a-u,ink,Vector2.zero);mesh.AddVert(b-v,ink,Vector2.zero);
            mesh.AddVert(c-w,ink,Vector2.zero);mesh.AddVert(d-z,ink,Vector2.zero);
            ink.a=0;
            mesh.AddVert(a+u,ink,Vector2.zero);mesh.AddVert(b+v,ink,Vector2.zero);
            mesh.AddVert(c+w,ink,Vector2.zero);mesh.AddVert(d+z,ink,Vector2.zero);
            Face(mesh,n,n+1,n+2,n+3);
            for(int i=0;i<4;i++){
                int j=(i+1)%4;
                Face(mesh,n+4+i,n+4+j,n+j,n+i);
            }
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
