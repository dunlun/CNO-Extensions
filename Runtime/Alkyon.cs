using UnityEngine;
using CnoEvil.Components;
using CnoEvil.Core;
using G=CnoEvil.Core.PortalMFDGraphics;
using PageId=CnoEvil.Config.CnoEvilConfig.PortalMFDPage;

namespace CnoExtensions
{
    sealed partial class Instruments
    {
        // Keep the native TSD root full size so the receiver inherits page
        // visibility and clipping, including during automatic EOTS changes.
        readonly Vector2 mapOffset;
        PortalPageRwr splitPage;
        Instruments splitView;
        bool SplitScope {get{return model==10 && Page is PortalPageRwr && w<220;}}

        void AttachSplit(TacScreenPortalMFD host){
            splitPage=new PortalPageRwr();
            splitPage.Create(host,PageId.RWR,Page.Root,Page.Width-w,h,false);
            splitPage.Root.anchoredPosition=new Vector2(w*.5f,0);
            G.Chip("Title",splitPage.Root,new Vector2(0,1),new Vector2(28,-12),
                   new Vector2(46,15),"RWR",9.5f,G.ChipGreenBg,G.MidGreen,G.PhosphorGreen,host.Font);
            splitPage.SetVisible(true);splitPage.OnShow();
            splitView=new Instruments(host,splitPage,model);
        }

        void ReleaseSplit(){
            if(splitPage==null)return;
            if(splitView!=null)splitView.Dispose();
            var root=splitPage.Root;
            if(root)root.gameObject.SetActive(false);
            splitPage.Dispose();
            if(root)Object.Destroy(root.gameObject);
            splitPage=null;splitView=null;
        }

        void SplitReadings(Aircraft ac,FlightSample f,Color ink){
            float cell=w/4;
            ui.Line(1,1,1,h-1,Panel.Curve,1.3f);
            ui.Line(4,44,w-4,44,Panel.Edge);
            ui.Line(4,232,w-4,232,Panel.Edge);
            ui.Line(4,252,w-4,252,Panel.Edge);
            if(!f.MissileAlert)
                ui.Center(cx,12,43,10,CountermeasureProgram.Runs(ac)?"PRG":"MAN",Panel.Green);
            ui.Center(cell*.5f,33,cell-2,10,f.SearchText,Panel.Green);
            ui.Center(cell*1.5f,33,cell-2,10,f.LockText,f.Locks>0?G.Amber:Panel.Green);
            ui.Center(cell*2.5f,33,cell-2,10,f.GuideText,f.Guidance>0?G.Missile:Panel.Green);
            ui.Center(cell*3.5f,33,cell-2,10,f.MissileText,f.Missiles>0?G.Missile:Panel.Green);
            ui.Center(w/6,242,w/3-2,11,f.Primary==null?"--":f.Kind,ink);
            ui.Center(cx,242,w/3-2,11,f.Primary==null?"REL --":"REL "+Bearing(f.Primary.RelativeBearing),Panel.Green);
            ui.Center(w*5/6,242,w/3-2,11,"SIG "+f.SignalText,ink);
            int[] cm=f.Countermeasures(ac);
            for(int i=0;i<4;i++){
                float x=(i+.5f)*cell;
                bool selected=i==f.SelectedCM;
                if(selected)ui.Fill(i*cell+3,256,cell-5,36,Panel.Green);
                if(i>0)ui.Line(i*cell,258,i*cell,290,Panel.Edge);
                ui.Center(x,266,cell-4,10,Names[i],selected?Panel.Dark:Panel.Dim);
                ui.Center(x,282,cell-4,14,f.CMText(i),selected?Panel.Dark:cm[i]<0?Panel.Dim:cm[i]==0?G.Amber:Panel.Green);
            }
        }
    }
}
