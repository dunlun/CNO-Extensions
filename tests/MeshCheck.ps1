$ErrorActionPreference='Stop'
$file=Get-Content "$PSScriptRoot\..\Runtime\Panel.cs" -Raw
function Slice($a,$b){$i=$file.IndexOf($a);$file.Substring($i,$file.IndexOf($b,$i)-$i)}
$src=@'
using System;
using System.Collections.Generic;
struct Vector2 {
 public float x,y;
 public Vector2(float x,float y){this.x=x;this.y=y;}
 public Vector2 normalized{get{return this*(1/(float)Math.Sqrt(x*x+y*y));}}
 public static Vector2 operator*(Vector2 v,float n){return new Vector2(v.x*n,v.y*n);}
 public static Vector2 operator-(Vector2 v,Vector2 u){return new Vector2(v.x-u.x,v.y-u.y);}
 public static Vector2 operator+(Vector2 v,Vector2 u){return new Vector2(v.x+u.x,v.y+u.y);}
 public static bool operator!=(Vector2 a,Vector2 b){return a.x!=b.x||a.y!=b.y;}
 public static bool operator==(Vector2 a,Vector2 b){return !(a!=b);}
 public override bool Equals(object o){return false;}public override int GetHashCode(){return 0;}
}
class Color{public int r=1,g=2,b=3,a=4;}
class Mathf{
 public static float Abs(float x){return Math.Abs(x);}
 public static float Lerp(float a,float b,float t){return a+(b-a)*t;}
 public const float Deg2Rad=.01745329252f;
 public static float Cos(float a){return (float)Math.Cos(a);}
 public static float Sin(float a){return (float)Math.Sin(a);}
 public static int CeilToInt(float x){return (int)Math.Ceiling(x);}
}
class Panel {
 int used,updates;float W=640,H=640;
 void SetVerticesDirty(){updates++;}
 static Color color=new Color();
 void Draw(int n){
 Begin();
 Fill(0,0,10,10,color);
 if(n%3!=0)Line(n%7,0,120,120,color);
 Arc(100,50,80,0,180,color,1);
 if(n%4==0)Arc(65,40,33,12,100+n%200,color,2);
 Arc(210,200,100,10,280,color,1);
 End();
 }
 public static void Check(){
 var p=new Panel();
 for(int i=0;i<10000;i++){
 if(i%151==0){p.Begin();p.Arc(60,40,68,0,360,color,1);}
 p.Draw(i);var fresh=new Panel();fresh.Draw(i);
 if(p.quads.Count!=fresh.quads.Count)throw new Exception("size");
 for(int j=0;j<p.quads.Count;j++){
 Quad a=p.quads[j],b=fresh.quads[j];
 if(a.A!=b.A||a.B!=b.B||a.C!=b.C||a.D!=b.D)throw new Exception("geometry");
 }
 int before=p.updates;p.Draw(i);if(p.updates!=before)throw new Exception("redundant update");
 }
 }
'@
$src+=(Slice 'struct Quad' 'readonly List<TextMeshProUGUI>').Replace('Color32','Color')
$src+=(Slice 'public void Begin' 'public void Text') -replace '(?s)for\(int i=used;.*?SetActive\(false\);','if(used>0)throw new Exception();'
$src+=(Slice 'public void Fill' 'protected override void OnPopulateMesh')
Add-Type -TypeDefinition ($src+'} public class MeshTest{public static void Run(){Panel.Check();}}')
[MeshTest]::Run()
'10000 cached vs fresh frames matched, identical repeats did not invalidate mesh'
