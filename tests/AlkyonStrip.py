"""Run the production strip remap on the installed AB-4 mesh, offline.

Windows, UnityPy and the .NET Framework compiler used by build.ps1.
Usage: python -B tests/AlkyonStrip.py <resources.assets>
"""
import os
from pathlib import Path
import struct
import subprocess
import sys
import tempfile

import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler


def verify(mesh):
    source = (Path(__file__).resolve().parents[1] / 'Runtime/StripGlass.cs').read_text(encoding='utf-8')
    methods = source[source.index('static Vector2 UV('):]
    check = """
using System;
namespace CnoExtensions {
    struct Vector2 {
        public float x,y;
        public Vector2(float x,float y){this.x=x;this.y=y;}
    }
    struct Vector3 {public float x,y,z;}
    class Test {
        static void Check(bool ok){if(!ok)throw new InvalidOperationException();}
        public static void Main(){
            var input=new System.IO.BinaryReader(Console.OpenStandardInput());
            var v=new Vector3[117];var uv=new Vector2[117];var tris=new int[252];
            for(int i=0;i<v.Length;i++){
                v[i].x=input.ReadSingle();v[i].y=input.ReadSingle();v[i].z=input.ReadSingle();
                uv[i]=new Vector2(input.ReadSingle(),input.ReadSingle());
            }
            for(int i=0;i<tris.Length;i++)tris[i]=input.ReadInt32();
            var updated=Remap(v,uv,tris);
            Check(updated.Length==246);
            var output=new System.IO.BinaryWriter(Console.OpenStandardOutput());
            for(int i=0;i<v.Length;i++){
                output.Write(v[i].x);output.Write(v[i].y);output.Write(v[i].z);
                output.Write(uv[i].x);output.Write(uv[i].y);
            }
            foreach(int n in updated)output.Write(n);
            output.Flush();
            tris[96]=0;
            try{Remap(v,uv,tris);}catch(InvalidOperationException){return;}
            throw new Exception("Unknown topology accepted");
        }
    """
    triangles = mesh.get_triangles()[0]
    assert len(mesh.m_Vertices) == 117 and len(triangles) == 84
    data = b''.join(struct.pack('<5f', *p, *uv) for p, uv in zip(mesh.m_Vertices, mesh.m_UV0))
    data += b''.join(struct.pack('<3i', *tri) for tri in triangles)
    with tempfile.TemporaryDirectory() as tmp:
        cs = Path(tmp) / 'Strip.cs'
        exe = cs.with_suffix('.exe')
        cs.write_text(check + methods, encoding='utf-8')
        csc = Path(os.environ['WINDIR']) / 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        subprocess.run([csc, '/nologo', '/optimize+', '/out:' + str(exe), cs], check=True)
        out = subprocess.run([exe], input=data, stdout=subprocess.PIPE, check=True).stdout

    vertices = list(struct.iter_unpack('<5f', out[:117*20]))
    indices = list(struct.iter_unpack('<3i', out[117*20:]))
    assert indices == [tuple(t) for i, t in enumerate(triangles) if i not in (32, 33)]
    for i, (x, y, z, u, v) in enumerate(vertices):
        if not (46 <= i <= 53 or 75 <= i <= 90):
            assert out[i*20:i*20+20] == data[i*20:i*20+20]
        else:
            assert 811 <= u*1024 <= 1015 and 13 <= v*512 <= 171
            assert (y, z) == tuple(mesh.m_Vertices[i][1:])
    for j, (width, lo, hi, bottom) in enumerate([
        (218, 812, 933, 67), (242, 812, 951, 14),
        (139, 937, 1014, 67), (427, 812, 1014, 120)
    ]):
        k = 75 + 4*j
        left, right, low_right, low_left = vertices[k:k+4]
        assert left[0] == low_left[0] and right[0] == low_right[0]
        assert left[0] == (vertices[k-3][0] if j else mesh.m_Vertices[75][0])
        assert abs((right[0]-left[0])/(vertices[57][0]-vertices[75][0])*1026-width) < .001
        assert [(a[3]*1024, a[4]*512) for a in vertices[k:k+4]] == [
            (lo, bottom+50), (hi, bottom+50), (hi, bottom), (lo, bottom)]
    assert vertices[88][0] == vertices[57][0]
    print("AB-4: four contiguous regions, two end caps, 82 triangles, surrounding displays unchanged; incompatible mesh rejected")


if __name__ == '__main__':
    env = UnityPy.load(sys.argv[1])
    raw = next(o.read() for o in env.objects if o.type.name == 'Mesh'
               and (o.peek_name() or '').lower() == 'fastbomber1_tacscreen')
    glass = MeshHandler(raw)
    glass.process()
    verify(glass)
