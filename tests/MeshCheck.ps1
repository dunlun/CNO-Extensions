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
 public static int trig;
 public static float Cos(float a){trig++;return (float)Math.Cos(a);}
 public static float Sin(float a){trig++;return (float)Math.Sin(a);}
 public static int CeilToInt(float x){return (int)Math.Ceiling(x);}
}
class Panel {
 int used,updates;float W=640,H=640;
 public Panel gameObject,transform;
 public bool activeSelf=true;
 public int sibling;
 public Panel(){gameObject=transform=this;}
 public void SetActive(bool value){activeSelf=value;}
 public void SetSiblingIndex(int index){sibling=index;}
 public int GetSiblingIndex(){return sibling;}
 public static Panel Create(object root,object font,string title,Vector2 offset,Vector2 size,float width,float height){
  return new Panel{W=width,H=height};
 }
 void SetVerticesDirty(){updates++;}
 static Color color=new Color();
 static void CircleCheck(){
  var current=new Panel();var reference=new Panel();
  current.Begin();current.Arc(0,0,16,0,360,color,2);current.End();
  int calls=Mathf.trig;
  for(int frame=0;frame<10000;frame++){
   float x=17+(frame*17%310)*.91f,y=21+(frame*47%290)*.95f;
   float r=frame%3==0?16:frame%3==1?13:2.6f+(frame%575)*.1f;
   float width=frame%2==0?2.5f:1.75f;
   current.Begin(frame%2);current.Arc(x,y,r,0,360,color,width);current.End();
   reference.Begin(frame%2);
   float px=0,py=0;
   for(int i=0;i<=30;i++){
    float angle=Mathf.Lerp(0,360,(float)i/30)*Mathf.Deg2Rad;
    float u=x+r*(float)Math.Cos(angle),v=y+r*(float)Math.Sin(angle);
    if(i>0)reference.Line(px,py,u,v,color,width,0);
    px=u;py=v;
   }
   reference.End();
   if(current.quads.Count!=30)throw new Exception("circle resolution");
   for(int j=0;j<30;j++){
    var a=current.quads[j];var b=reference.quads[j];
    if(a.A!=b.A||a.B!=b.B||a.C!=b.C||a.D!=b.D||a.Ink!=b.Ink||a.Caps!=b.Caps)
      throw new Exception("moving circle geometry");
   }
  }
  if(Mathf.trig!=calls)throw new Exception("recomputed circle samples");
  Console.WriteLine("10000 moving circles matched original vertices; zero circle sin/cos calls after warm-up");
 }
 public static Color Green=new Color(),Edge=new Color(),Dim=new Color();
 static void Moving(Panel p,int frame,float r){
  float a=frame*Mathf.Deg2Rad,x=320+Mathf.Sin(a)*r*.6f,y=320-Mathf.Cos(a)*r*.6f;
  p.Line(x,y,320+Mathf.Sin(a)*r,320-Mathf.Cos(a)*r,color,1.7f);
  p.Arc(x,y,13*r/132,0,360,color,2);
 }
 static void GridCheck(){
  int frames=0,saved=0;
  foreach(float r in new float[]{92,120,126,132,147}){
   var grid=new Panel();var dynamicLayer=new Panel();var combined=new Panel();
   grid.Begin();DrawGrid(grid,320,320,r);grid.End();
   int expected=r>120?372:222;
   if(grid.updates!=1||grid.quads.Count!=expected)throw new Exception("grid geometry");
   for(int i=0;i<360;i++){
    combined.Begin();DrawGrid(combined,320,320,r);Moving(combined,i,r);combined.End();
    dynamicLayer.Begin();Moving(dynamicLayer,i,r);dynamicLayer.End();
    if(combined.quads.Count!=expected+dynamicLayer.quads.Count)throw new Exception("layer size");
    for(int j=0;j<combined.quads.Count;j++){
     var a=combined.quads[j];var b=j<expected?grid.quads[j]:dynamicLayer.quads[j-expected];
     if(a.A!=b.A||a.B!=b.B||a.C!=b.C||a.D!=b.D||a.Ink!=b.Ink||a.Caps!=b.Caps)
      throw new Exception("layer geometry");
    }
    if(i>0)saved+=4*expected;
    frames++;
   }
   if(grid.updates!=1||dynamicLayer.updates!=360)throw new Exception("layer invalidations");
  }
  Console.WriteLine("{0} split vs combined RWR frames matched; {1} fewer grid vertices in dirty meshes",frames,saved);
 }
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
 CircleCheck();
 GaugeCheck();
 GridCheck();
 MapCheck();
 PageTest.Check();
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
$file=Get-Content "$PSScriptRoot\..\Runtime\Gauges.cs" -Raw -Encoding UTF8
$src+=Slice 'struct GaugeNumber' 'static object Get'
$src+=Slice 'static readonly Vector2[] ticks' 'void Dial('
$src+=@'
 static void GaugeCheck(){
  var a=new Panel();var b=new Panel();
  var pct=new GaugeNumber();var deg=new GaugeNumber();
  for(int n=0;n<10000;n++){
   float x=50+(n%3)*120,y=70+(n%137),r=39+(n%201)*.1f;
   a.Begin();b.Begin();
   if(n%2==0){a.Fill(1,2,3,4,Green);b.Fill(1,2,3,4,Green);}
   int calls=Mathf.trig;
   for(int ring=0;ring<2;ring++){
    float radius=ring==0?r:r*.79f,weight=ring==0?1.8f:r*.10f;
    a.Arc(x,y,radius,137,403,Edge,weight);
    float px=0,py=0;
    for(int j=0;j<=23;j++){
     float angle=Mathf.Lerp(137,403,j/23f)*Mathf.Deg2Rad;
     float u=x+radius*(float)Math.Cos(angle),v=y+radius*(float)Math.Sin(angle);
     if(j>0)b.Line(px,py,u,v,Edge,weight,0);
     px=u;py=v;
    }
   }
   DialTicks(a,x,y,r);
   if(n>0 && Mathf.trig!=calls)throw new Exception("fixed dial trig");
   for(int j=0;j<=20;j++){
    float angle=(137+13.3f*j)*Mathf.Deg2Rad;
    float u=(float)Math.Cos(angle),v=(float)Math.Sin(angle),from=r*(j%5==0?.86f:.91f);
    b.Line(x+from*u,y+from*v,x+r*u,y+r*v,Dim,j%5==0?2:1);
   }
   a.End();b.End();
   if(a.quads.Count!=b.quads.Count)throw new Exception("dial size");
   for(int j=0;j<a.quads.Count;j++){
    var u=a.quads[j];var v=b.quads[j];
    if(u.A!=v.A||u.B!=v.B||u.C!=v.C||u.D!=v.D||u.Ink!=v.Ink||u.Caps!=v.Caps)
      throw new Exception("dial mismatch");
   }
   float value=(n-1000)*.025f;
   string p=pct.Format(value,"%"),d=deg.Format(value,"\u00b0");
   if(p!=value.ToString("0")+"%" || d!=value.ToString("0")+"\u00b0" ||
      !object.ReferenceEquals(p,pct.Format(value,"%")) || !object.ReferenceEquals(d,deg.Format(value,"\u00b0")))
     throw new Exception("gauge readout");
  }
  Console.WriteLine("10000 dial meshes and readouts matched; zero fixed tick and scale trig calls after warm-up");
 }
'@
$file=Get-Content "$PSScriptRoot\..\Runtime\OpenScope.cs" -Raw
$src+=Slice 'public static void DrawGrid' 'public void Draw('
$file=Get-Content "$PSScriptRoot\..\Runtime\WideTsd.cs" -Raw
$src+=Slice 'static int MapGeometryKey' 'TextMeshProUGUI nativeCard'
$src+=Slice 'struct MapLayout' 'sealed class MapCard'
$src+=@'
 static readonly Color warning=new Color{r=204},dark=new Color{r=64};
 static void MapCheck(){
  var cached=new Panel();var full=new Panel();
  int previous=-1,skips=0;
  var layout=new MapLayout(421.4847f,296);
  for(int i=0;i<10000;i++){
   bool frames=i%211<164,alert=i%113>=70,flash=i%5<3;
   int key=MapGeometryKey(frames,alert,flash);
   bool same=previous==key;
   int before=cached.updates;
   cached.Begin();full.Begin();
   if(same){cached.KeepGeometry();skips++;}
   for(int pass=0;pass<(same?1:2);pass++){
    var p=pass==0?full:cached;
    if(frames)for(int side=-1;side<=1;side+=2)for(int row=0;row<2;row++){
     float dy=row==0?-layout.Far:layout.Near;
     float x=210+side*201,y=layout.Center+dy,last=210+side*layout.Reach(dy);
     p.Line(x,y,x,y+31,Green);p.Line(x,y,last,y,Green);
     for(int j=1;j<=8;j++){
      float d=dy+j*31f/8,next=210+side*layout.Reach(d);
      p.Line(last,layout.Center+d-31f/8,next,layout.Center+d,Green);
      last=next;
     }
    }
    if(alert)p.Band(147,273,2,130,290,22,flash?warning:dark);
    if(frames||alert)p.Line(frames?1:130,22,frames?419:290,22,Green);
   }
   cached.End();full.End();
   if(cached.quads.Count!=full.quads.Count || (same && cached.updates!=before))throw new Exception("map reuse");
   for(int j=0;j<full.quads.Count;j++){
    Quad a=cached.quads[j],b=full.quads[j];
    if(a.A!=b.A||a.B!=b.B||a.C!=b.C||a.D!=b.D||a.Ink!=b.Ink)throw new Exception("map state");
   }
   previous=key;
  }
  Console.WriteLine("10000 simulated map frames matched, {0} geometry passes skipped",skips);
 }
'@
$file=Get-Content "$PSScriptRoot\..\Runtime\Instruments.cs" -Raw
$src+=@'
 class PageTest {
  public object Root=new object();
  public float Width=420,Height=296;
  PageTest Page{get{return this;}}
  Panel grid,ui=new Panel{sibling=6};
  float w=420,h=296,cx=210,cy=150,radius=132;
  public static void Check(){
   var page=new PageTest();
   page.SetGrid(false);
   if(page.grid!=null)throw new Exception("native view created a grid");
   page.SetGrid(true);
   var original=page.grid;
   if(original.sibling!=6||!original.activeSelf)throw new Exception("grid placement");
   for(int i=0;i<1000;i++){
    page.SetGrid(true);
    if(!original.activeSelf)throw new Exception("hidden custom grid");
    page.SetGrid(false);
    if(original.activeSelf)throw new Exception("grid over native page");
   }
   if(original!=page.grid||original.updates!=1)throw new Exception("grid recreated");
  }
'@
$src+=(Slice 'void SetGrid(' 'void Receiver(').Replace('OpenScope.DrawGrid','Panel.DrawGrid').Replace('Vector2.zero','new Vector2()').Replace('if(!grid)','if(grid==null)')
$src+='}'
Add-Type -TypeDefinition ($src+'} public class MeshTest{public static void Run(){Panel.Check();}}')
[MeshTest]::Run()
'10000 cached vs fresh frames matched, identical repeats did not invalidate mesh'
