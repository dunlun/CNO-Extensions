using System;
using System.Collections.Generic;
using BepInEx.Logging;
using CnoEvil.Components;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using G=CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // Draw last inside each native glass area. Keep all source components running:
    // the game still owns engine damage events, unit conversions and warning colours.
    sealed class Gauges:IDisposable
    {
        readonly List<Face> faces=new List<Face>();
        readonly ManualLogSource log;
        public Gauges(TacScreenPortalMFD host,int model,ManualLogSource logger)
        {
            log=logger;
            var canvas=Fleet.CanvasOf(host);
            if(!canvas)return;
            var apps=new List<MonoBehaviour>();
            if(model==0)apps.AddRange(canvas.GetComponentsInChildren<PropGauge>(true));
            if(model==7)apps.AddRange(canvas.GetComponentsInChildren<NozzleGauge>(true));
            if(model>=6)apps.AddRange(canvas.GetComponentsInChildren<EngineTelemetry>(true));
            if(model>=8 && model<=Fleet.Ibis)apps.AddRange(canvas.GetComponentsInChildren<StatusGauges>(true));
            foreach(var app in apps){
                try{
                    var root=app.transform as RectTransform;
                    if(!root || root==canvas.transform)continue;
                    var b=RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform,root);
                    var area=((RectTransform)canvas.transform).rect;
                    if(!(model>=Fleet.Ibis && app is EngineTelemetry) &&
                       (b.size.x*b.size.y>area.width*area.height*.18f || root.rect.width<1 || root.rect.height<1)){
                        log.LogWarning("Skipping ambiguous "+app.name+" bounds "+b.size);continue;
                    }
                    var face=new Face(host,app,root,model);
                    faces.Add(face);
                    log.LogInfo("Gauge: "+app.GetType().Name+" "+app.name+" "+root.rect);
                }catch(Exception e){log.LogWarning("Native gauge retained: "+e.Message);}
            }
            log.LogInfo("Gauge surfaces: "+faces.Count+" / "+apps.Count);
        }
        public void Refresh(FuelPlan plan){
            for(int i=faces.Count-1;i>=0;i--){
                try{faces[i].Draw(plan);}
                catch(Exception ex){
                    faces[i].Dispose();faces.RemoveAt(i);
                    log.LogWarning("Reverted instrument: "+ex.Message);
                }
            }
        }
        public void Dispose(){foreach(var f in faces)f.Dispose();faces.Clear();}

        sealed class Face:IDisposable
        {
            readonly MonoBehaviour app;
            readonly Aircraft ac;
            readonly Panel p;
            readonly int model;
            readonly float w,h;
            readonly object gauge;
            readonly TMP_Text status,reading,rpm,aoa,power,mass,twr;
            readonly PropGauge propGauge;
            readonly TMP_Text propRpm;
            readonly string engineName;
            readonly float max;
            readonly bool preferThrust;
            readonly Image circle;
            readonly CanvasGroup native;
            readonly bool addedGroup;
            readonly float originalAlpha;
            GaugeNumber first,second;
            struct GaugeNumber {
                float last;
                string text;
                // Each field belongs to one fixed readout and suffix.
                public string Format(float value,string suffix){
                    if(text==null || value!=last){
                        text=value.ToString("0")+suffix;
                        last=value;
                    }
                    return text;
                }
            }
            static object Get(object obj,string key){return Fleet.Field(obj,key);}
            static TMP_Text Label(object obj,string key){return Get(obj,key) as TMP_Text;}
            public Face(TacScreenPortalMFD host,MonoBehaviour source,RectTransform root,int index)
            {
                app=source;ac=host.Aircraft;model=index;
                w=220;h=220;
                if(app is PropGauge){
                    w=150;h=220;
                    rpm=Label(app,"rpmText");aoa=Label(app,"aoaText");power=Label(app,"powerText");
                    if(!rpm||!aoa||!power)throw new Exception("Prop fields unavailable");
                }else if(app is NozzleGauge){
                    w=236;h=150;
                }else if(app is StatusGauges){
                    w=index==10?176:index==9?131:144;h=288;
                    if(index==Fleet.Ibis){w=300;h=216;}
                    gauge=Get(app,"irLevelGauge");
                    mass=Label(app,"massValue");twr=Label(app,"twrValue");
                    reading=Label(gauge,"reading");circle=Get(gauge,"circle") as Image;
                    if(!reading||!mass||!twr||!circle)throw new Exception("Status fields unavailable");
                }else{
                    if(index==7){w=256;h=194;}
                    if(index==8){w=100;h=364;}
                    if(index==9){w=266;h=154;}
                    if(index==10){w=100;h=246;}
                    if(index>=Fleet.Ibis){w=240;h=126;}
                    if(index==Fleet.Tarantula){
                        w=360;h=169;
                        propGauge=root.GetComponentInChildren<PropGauge>(true);
                        propRpm=Label(propGauge,"rpmText");
                        aoa=Label(propGauge,"aoaText");power=Label(propGauge,"powerText");
                        if(!propRpm||!aoa||!power)throw new Exception("Prop telemetry unavailable");
                    }
                    status=Label(app,"statusDisplay");
                    engineName=index>=Fleet.Ibis?RotorLabel(app.name):
                        ((string)Get(app,"engineName")??app.name).ToUpperInvariant().Replace("ENGINE","ENG");
                    gauge=Get(app,"thrustGauge");
                    reading=Label(gauge,"reading");rpm=Label(Get(app,"rpmGauge"),"reading");
                    preferThrust=(bool)Get(app,"preferDisplayThrust");
                    if(!status||!rpm||!reading)throw new Exception("Engine fields unavailable");
                }
                if(gauge!=null)max=(float)Get(gauge,"maxValue");
                if(app is PropGauge){
                    // CI-22 COIN_targetScreen: UV tile x=823..1017, y=366..501.
                    // The native 100-square pivot is scaled to 75, while its
                    // circle extends to 125. Share the parent power/boot group
                    // and suppress only the native dial via Show().
                    var glass=root.parent as RectTransform;
                    if(!glass || glass.name!="TopRightPanel")throw new Exception("Unknown CI-22 prop panel");
                    p=Panel.Create(glass,host.Font,"Gauge_Prop",new Vector2(-4,-3),
                        new Vector2(130,188),w,h);
                    p.transform.localRotation=root.localRotation;
                }else if(app is NozzleGauge){
                    // EW1_targetScreen: center (361.6,73.45), angled corners.
                    // The native 100x100 pivot is below the center of the glass.
                    var canvas=(RectTransform)Fleet.CanvasOf(host).transform;
                    Vector2 unit=new Vector2(canvas.rect.width/1024,canvas.rect.height/512);
                    p=Panel.Create(canvas,host.Font,"Gauge_Nozzle",
                        Vector2.Scale(new Vector2(361.6f-512,73.45f-256),unit),
                        Vector2.Scale(new Vector2(146,104),unit),w,h);
                }else if(index>=Fleet.Ibis && app is EngineTelemetry){
                    // Fixed UV tiles: UH rows start with zero-size layout children.
                    // Isolate each replacement from the native vertical layout.
                    var canvas=(RectTransform)Fleet.CanvasOf(host).transform;
                    var unit=new Vector2(canvas.rect.width/1024,canvas.rect.height/512);
                    Vector2 center,tile;
                    if(index==Fleet.Tarantula){
                        int slot=Array.IndexOf(new[]{"TelemetryTurbine_FL","TelemetryTurbine_FR","TelemetryTurbine_RL","TelemetryTurbine_RR"},root.name);
                        if(slot<0)throw new Exception(root.name);
                        center=new Vector2(129.5f+255.4f*slot,72);tile=new Vector2(250,126);
                    }else{
                        bool uh=index==Fleet.Ibis;
                        int slot=Array.IndexOf(uh?new[]{"TelemetryTurbineL","TelemetryShaftL","TelemetryFanL",
                            "TelemetryTurbineR","TelemetryShaftU","TelemetryFanR"}:
                            new[]{"TelemetryTurbineL","TelemetryTurbineR","TelemetryTailDuct"},root.name);
                        if(slot<0)throw new Exception(root.name);
                        float pitch=uh?97:94;
                        center=new Vector2(uh?(slot<3?695.5f:912):894.5f,(uh?360:366.5f)+(1-slot%3)*pitch);
                        tile=new Vector2(uh?214:218,pitch);
                    }
                    p=Panel.Create(canvas,host.Font,"Gauge_"+root.name,
                        Vector2.Scale(center-new Vector2(512,256),unit),Vector2.Scale(tile,unit),w,h);
                }else if((index==10 || index==8) && app is EngineTelemetry){
                    // The AB-4 packs ENG1/2 above ENG3/4 in its texture. A child
                    // of engN becomes another entry in the native layout group.
                    bool bomber=index==8;
                    int slot=Array.IndexOf(bomber?new[]{"engL","engR"}:new[]{"eng1","eng2","eng3","eng4"},root.name);
                    if(slot<0)throw new Exception("Unknown engine surface "+root.name);
                    var canvas=(RectTransform)Fleet.CanvasOf(host).transform;
                    Vector2 unit=new Vector2(canvas.rect.width/1024,canvas.rect.height/512);
                    Vector2 center=bomber?new Vector2(slot==0?652.25f:746.75f,320):
                        new Vector2(slot%2==0?647.25f:751.85f,slot<2?383.25f:127.75f);
                    Vector2 tile=bomber?new Vector2(93.5f,339.6f):new Vector2(103,252);
                    p=Panel.Create(canvas,host.Font,"Gauge_"+root.name,
                        Vector2.Scale(center-new Vector2(512,256),unit),
                        Vector2.Scale(tile,unit),w,h);
                }else p=Panel.Create(root,host.Font,"Gauge",Vector2.zero,root.rect.size,w,h);
                if(p.transform.parent!=root){
                    native=root.GetComponent<CanvasGroup>();
                    addedGroup=!native;
                    if(addedGroup)native=root.gameObject.AddComponent<CanvasGroup>();
                    originalAlpha=native.alpha;
                }
                p.gameObject.SetActive(false);
            }
            void Show(bool visible){
                if(p && p.gameObject.activeSelf!=visible)p.gameObject.SetActive(visible);
                float alpha=visible?0:originalAlpha;
                if(native && native.alpha!=alpha)native.alpha=alpha;
            }
            public void Dispose(){
                Show(false);
                if(addedGroup && native)UnityEngine.Object.Destroy(native);
                if(p)UnityEngine.Object.Destroy(p.gameObject);
            }
            void Band(float y){
                p.Fill(5,y-2,w-10,4,Panel.Edge);p.Line(5,y-2,w-5,y-2,Panel.Curve);
                for(int i=0;i<3;i++)p.Line(9+6*i,y+2,12+6*i,y-2,Panel.Green,1.4f);
            }
            void Tick(float x,float y,float a,float from,float to,Color color,float width){
                float u=Mathf.Cos(a*Mathf.Deg2Rad),v=Mathf.Sin(a*Mathf.Deg2Rad);
                p.Line(x+from*u,y+from*v,x+to*u,y+to*v,color,width);
            }
            static readonly Vector2[] ticks=MakeTicks();
            static Vector2[] MakeTicks(){
                var result=new Vector2[21];
                for(int i=0;i<result.Length;i++){
                    float a=(137+13.3f*i)*Mathf.Deg2Rad;
                    result[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                }
                return result;
            }
            static void DialTicks(Panel p,float x,float y,float r){
                for(int i=0;i<ticks.Length;i++){
                    var t=ticks[i];
                    bool major=i%5==0;
                    float from=r*(major?.86f:.91f);
                    p.Line(x+from*t.x,y+from*t.y,x+r*t.x,y+r*t.y,Panel.Dim,major?2:1);
                }
            }
            void Dial(float x,float y,float r,string title,string value,float amount,Color ink){
                float end=137+266*Mathf.Clamp01(amount);
                p.Arc(x,y,r,137,403,Panel.Edge,1.8f);
                p.Arc(x,y,r*.79f,137,403,Panel.Edge,r*.10f);
                if(end>137)p.Arc(x,y,r*.79f,137,end,ink,r*.11f);
                DialTicks(p,x,y,r);
                Tick(x,y,end,r*.69f,r*1.04f,Color.white,r*.06f);
                p.Center(x,y-r*.05f,r*1.4f,r*Mathf.Min(.49f,2.1f/Mathf.Max(1,value.Length)),value,ink);
                p.Center(x,y+r*.48f,r*1.35f,r*.26f,title,Panel.Dim);
            }
            void Pair(float y,string key,string text,float size){
                p.Text(9,y,41,size*.8f,key,Panel.Dim);
                p.Text(47,y,w-56,Mathf.Min(size,(w-56)*1.5f/Mathf.Max(1,text.Length)),text,Panel.Green,TextAlignmentOptions.Right);
            }
            public void Draw(FuelPlan plan){
                if(!app||!p)throw new Exception("Instrument removed");
                if(!app.gameObject.activeInHierarchy){Show(false);return;}
                if(!app.enabled && !(app is EngineTelemetry)){Show(false);return;}
                p.Begin();p.Fill(0,0,w,h,Panel.Dark);
                float cut=app is NozzleGauge?17:app is PropGauge?11:0;
                p.Line(1+cut,1,w-1-cut,1,Panel.Edge);p.Line(1+cut,h-1,w-1-cut,h-1,Panel.Edge);
                p.Line(1,1+cut,1,h-1-cut,Panel.Edge);p.Line(w-1,1+cut,w-1,h-1-cut,Panel.Edge);
                if(cut>0){
                    p.Line(1,1+cut,1+cut,1,Panel.Edge);p.Line(w-1-cut,1,w-1,1+cut,Panel.Edge);
                    p.Line(1,h-1-cut,1+cut,h-1,Panel.Edge);p.Line(w-1-cut,h-1,w-1,h-1-cut,Panel.Edge);
                }
                if(app is PropGauge){
                    var prop=Get(app,"source") as ConstantSpeedProp;
                    if(!prop){Show(false);return;}
                    p.Center(75,14,130,17,"PROP",Panel.Green);Band(28);
                    Dial(75,92,55,"RPM",rpm.text,prop.GetRPMRatio(),rpm.color);
                    Band(149);Pair(167,"AOA",aoa.text,19);Pair(200,"PWR",power.text,17);
                    p.Line(10,183,140,183,Panel.Edge);
                }else if(app is NozzleGauge){
                    var nozzle=Get(app,"system") as INozzleGauge;
                    if(nozzle==null){Show(false);return;}
                    float range=Mathf.Abs((float)Get(app,"inputRange"));
                    float cmd=Mathf.Clamp01(1-ac.GetInputs().customAxis1)*range;
                    Nozzle(nozzle.GetNozzleAngle(),cmd,range);
                }else if(app is StatusGauges && model==Fleet.Ibis){
                    Dial(150,84,59,"HEAT",reading.text,circle.fillAmount/.84f,circle.color);
                    for(int i=0;i<2;i++){
                        float x=i==0?46:254,v=i==0?ac.GetFuelLevel():ac.GetInputs().throttle;
                        Color ink=i==0&&v<.15f?G.Amber:Panel.Green;
                        p.Center(x,18,80,16,i==0?"FUEL":"COLL",Panel.Dim);
                        int bars=Mathf.RoundToInt(v*20);
                        for(int j=0;j<20;j++)p.Fill(x-19,127-j*4.9f,38,3.8f,j<bars?ink:Panel.Edge);
                        p.Center(x,149,80,19,i==0?first.Format(v*100,"%"):second.Format(v*100,"%"),ink);
                    }
                    Band(168);
                    p.Text(9,191,120,15,"MASS "+mass.text,Panel.Green);
                    p.Text(130,191,161,14,"TWR "+twr.text,Panel.Green,TextAlignmentOptions.Right);
                }else if(app is StatusGauges){
                    for(int i=0;i<2;i++){
                        float x=w*(i==0?.255f:.745f),v=i==0?ac.GetFuelLevel():ac.GetInputs().throttle;
                        p.Center(x,15,62,14,i==0?"FUEL":"THR",Panel.Dim);
                        var ink=i==0&&v<.15f?G.Amber:Panel.Green;
                        int bars=Mathf.RoundToInt(v*20);
                        for(int j=0;j<20;j++)p.Fill(x-13,108-j*4.3f,26,3.2f,j<bars?ink:Panel.Edge);
                        p.Center(x,126,60,16,i==0?first.Format(v*100,"%"):second.Format(v*100,"%"),ink);
                    }
                    Band(142);Dial(w/2,187,39,"HEAT",reading.text,circle.fillAmount/.84f,circle.color);
                    p.Line(8,229,w-8,229,Panel.Edge);Pair(245,"MASS",mass.text,15);Pair(269,"TWR",twr.text,15);
                }else if(!DrawEngine(plan)){Show(false);return;}
                p.End();
                Show(true);
            }
            static string RotorLabel(string name){
                switch(name){
                    case "TelemetryTurbineL":return "L TURBINE";
                    case "TelemetryTurbineR":return "R TURBINE";
                    case "TelemetryShaftL":return "LOWER SHAFT";
                    case "TelemetryShaftU":return "UPPER SHAFT";
                    case "TelemetryFanL":return "L FAN";
                    case "TelemetryFanR":return "R FAN";
                    case "TelemetryTailDuct":return "TAIL DUCT";
                    default:return name.Replace("TelemetryTurbine_","").ToUpperInvariant()+" TURBINE";
                }
            }
            Readout imperialEngine;
            void FuelRow(float y,string key,string value,Color color){
                p.Text(10,y,74,14,key,Panel.Dim);
                p.Text(84,y,126,Mathf.Min(17,183f/value.Length),value,color,TextAlignmentOptions.Right);
            }
            bool DrawEngine(FuelPlan plan){
                var motor=Get(app,"engineInterface") as IEngine;
                if(!(motor as UnityEngine.Object))return false;
                float ratio=motor.GetRPMRatio();
                bool kw=motor is IPowerSource && !(preferThrust && motor is IThrustSource);
                float level=kw && motor is IPowerSource?((IPowerSource)motor).GetPower()*.001f:
                    motor is IThrustSource?((IThrustSource)motor).GetThrust():0;
                string unit=kw?"kW":"kN";
                string value=reading.text;
                if(!DisplayUnits.Metric){
                    unit=kw?"hp":"lbf";
                    if(!string.IsNullOrEmpty(value) && value!="--")
                        value=imperialEngine.WithUnit(Mathf.RoundToInt(level*(kw?1.34102f:.224809f)),"");
                }
                level=max>0?level/max:0;
                int state=Convert.ToInt32(Get(app,"engineState"));
                Color ink=state==2?G.Missile:state==1?G.Amber:Panel.Green;
                if(model>=Fleet.Ibis){
                    p.Text(9,13,134,14,engineName,Panel.Green);
                    p.Text(w-101,13,92,12,status.text,ink,TextAlignmentOptions.Right);
                    Band(26);
                    Dial(60,77,45,"RPM",rpm.text,ratio/1.1f,ink);
                    Dial(180,77,45,unit,value,level,ink);
                    if(model==Fleet.Tarantula){
                        var prop=Get(propGauge,"source") as ConstantSpeedProp;
                        if(!prop)return false;
                        Dial(300,77,45,"PROP",propRpm.text,prop.GetRPMRatio(),propRpm.color);
                        p.Line(8,123,w-8,123,Panel.Edge);
                        p.Center(90,145,170,16,"AOA "+aoa.text,Panel.Dim);
                        p.Center(265,145,175,16,"PWR "+power.text,Panel.Dim);
                    }
                    return true;
                }
                string title=engineName;
                bool fuel=model==6 && plan!=null && (title=="ENG_L" || title=="ENG_R");
                float top=w==100?53:model==6?(fuel?52:65):model==7?46:34;
                bool stacked=w==100||model==6;
                float titleWidth=stacked?w-8:w-107;
                p.Center(stacked?w/2:5+titleWidth/2,stacked?15:top/2,titleWidth,
                    Mathf.Min(17,titleWidth*1.5f/Mathf.Max(1,title.Length)),title,Panel.Green);
                float sx=stacked?w/2:w-53,sy=stacked?top-16:top/2;
                p.Fill(sx-44,sy-10,88,20,state==0?Panel.Edge:ink);
                p.Center(sx,sy,86,Mathf.Min(15,129f/Mathf.Max(1,status.text.Length)),status.text,state==0?Panel.Green:Panel.Dark);
                Band(top);
                if(w==100){
                    float step=(h-top)/(model==8?3:2);
                    Dial(50,top+step*.5f,43,unit,value,level,ink);
                    Dial(50,top+step*1.5f,43,"RPM",rpm.text,ratio,ink);
                    if(model==8){
                        float thr=ac.GetInputs().throttle;
                        Dial(50,top+step*2.5f,43,"THR",first.Format(100*thr,"%"),thr,ink);
                    }
                }else if(fuel){
                    p.Line(110,61,110,148,Panel.Edge);
                    Dial(55,103,42,unit,value,level,ink);
                    Dial(165,103,42,"RPM",rpm.text,ratio,ink);
                    Band(154);
                    if(title=="ENG_L"){
                        FuelRow(172,"FUEL",plan.Level,plan.Low?G.Amber:Panel.Green);
                        FuelRow(201,"BURN",plan.Flow,Panel.Green);
                    }else{
                        FuelRow(172,"END H:M",plan.Hours,Panel.Green);
                        FuelRow(201,"RTB Δ",plan.Margin,float.IsNaN(plan.Minutes)?Panel.Dim:
                            plan.Minutes<0?G.Missile:plan.Minutes<5?G.Amber:Panel.Green);
                    }
                }else{
                    float left=model==9?.75f:.25f,y=(top+h)/2,r=Mathf.Min(w*.215f,(h-top)*.422f);
                    p.Line(w/2,top+12,w/2,h-12,Panel.Edge);
                    Dial(w*left,y,r,unit,value,level,ink);
                    Dial(w*(1-left),y,r,"RPM",rpm.text,ratio,ink);
                }
                return true;
            }
            void Nozzle(float angle,float cmd,float range){
                p.Text(18,16,110,18,"NOZZLE",Panel.Green);
                p.Text(w-98,16,80,22,first.Format(angle,"°"),Panel.Green,TextAlignmentOptions.Right);
                Band(31);p.Text(18,65,58,16,"CMD",Panel.Dim);
                p.Text(18,89,58,21,second.Format(cmd,"°"),G.Amber);
                const float x=128,y=52;
                p.Arc(x,y,77,0,range,Panel.Edge,2);
                if(angle>0)p.Arc(x,y,68,0,angle,Panel.Curve,5);
                for(int i=0;i<=range;i+=5)Tick(x,y,i,i%15==0?68:72,77,Panel.Dim,1.4f);
                Tick(x,y,cmd,79,90,G.Amber,6);
                float u=Mathf.Cos(angle*Mathf.Deg2Rad),v=Mathf.Sin(angle*Mathf.Deg2Rad);
                p.Arc(x,y,10,0,360,Panel.Green,2);
                p.Arc(x,y,4,0,360,Panel.Curve,2);
                for(int s=-1;s<=1;s+=2){
                    p.Line(x-s*10*v,y+s*10*u,x+35*u-s*7*v,y+35*v+s*7*u,Panel.Green,2);
                    p.Line(x+73*u,y+73*v,x+63*u-s*5*v,y+63*v+s*5*u,Panel.Green,2);
                }
                for(int d=23;d<=35;d+=12)p.Line(x+d*u-7*v,y+d*v+7*u,x+d*u+7*v,y+d*v-7*u,Panel.Green,2);
                Tick(x,y,angle,35,73,Panel.Green,2);
            }
        }
    }
}
