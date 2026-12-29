using System;
using CnoEvil.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // All lengths are page units. MapSize, global position, heading and range
    // remain the native plan page's responsibility, including non-square maps.
    struct MapLayout
    {
        public const float HeaderBottom=22;
        public readonly float Center,Radius,Rail,Scale,Near,Far;
        public readonly float ReceiverRadius;
        public MapLayout(float width,float height){
            Scale=Math.Min(1,width/380);
            Center=(height+20)*.5f;
            Far=Center-31;
            Near=Far-31*Scale;
            float span=width*.5f-76*Scale;
            Rail=(float)Math.Sqrt(Math.Max(span*span+Near*Near,Far*Far+400));
            Radius=Math.Min(Math.Min(width*.5f-10,Center-32.5f),Rail-12);
            // The narrow EW-25 display still needs room for its side columns.
            ReceiverRadius=Math.Min(Radius,width*.5f-72);
        }
        public float Reach(float dy){
            return (float)Math.Sqrt(Math.Max(0,Rail*Rail-dy*dy));
        }
    }

    // Use the display's own identification and rounded distance. Never obtain a
    // more precise position or label from the selected unit.
    sealed class MapCard
    {
        string previous;
        bool metric;
        public string Name="--",Bearing="BRG --",Range="--";
        public void Read(string value){
            if(previous==value && metric==DisplayUnits.Metric)return;
            metric=DisplayUnits.Metric;
            previous=value;
            Name=Range="--";Bearing="BRG --";
            if(string.IsNullOrEmpty(value))return;
            int brg=value.IndexOf("\nBRG ",StringComparison.Ordinal);
            int rng=value.IndexOf("\nRNG ",StringComparison.Ordinal);
            if(brg<1 || rng<brg+6)return;
            Name=value.Substring(0,brg).Trim();
            string b=value.Substring(brg+5,rng-brg-5).Trim();
            int degrees;
            if(int.TryParse(b,out degrees) && degrees>=0 && degrees<=360)
                Bearing="BRG "+(degrees==360?"000":b)+"°";
            string distance=value.Substring(rng+5).Trim();
            if(distance.Length>0 && distance!="---")Range=DisplayUnits.Coarse(distance);
        }
    }

    sealed partial class Instruments
    {
        public readonly bool MapRequested;
        public readonly bool DetailRequested;
        TerrainDetail terrainDetail;
        float nativeMapRadius;
        public void MoveTerrain(Aircraft ac,MapPosition position){
            if(runwayPanel && runwayRange!=Page.RangeState && runwayPanel.enabled)runwayPanel.enabled=false;
            if(terrainDetail==null)return;
            float range=Page.RangeState;
            if(range>0)terrainDetail.Move(ac,position,nativeMapRadius/(range*1000f));
        }
        readonly bool wideTerrain;
        readonly MapLayout mapLayout;
        int mapGeometry=-1;
        // For a fitted 09B page, only the frame switch and warning phase
        // change its mesh. Terrain, contacts and the grid have separate layers.
        static int MapGeometryKey(bool frames,bool alert,bool flash){
            return (frames?1:0) | (alert?(flash?4:2):0);
        }
        TextMeshProUGUI nativeCard;
        MapCard mapCard;
        Readout indicated,altitude;
        float lastKm=-1;
        bool lastMetric;
        string mapRange,originalRange,cardSource,cardShown;
        TMP_Text rangeLabel,rangeCard;
        string ScaleLabel(float km){
            if(lastKm!=km || lastMetric!=DisplayUnits.Metric){
                lastKm=km;lastMetric=DisplayUnits.Metric;
                mapRange=km>0?DisplayUnits.Distance(km,true):"--";
            }
            return mapRange;
        }
        void BindRangeLabels(){
            var chip=Page.Root.Find("RangeChip");
            if(chip)rangeLabel=chip.GetComponentInChildren<TMP_Text>(true);
            if(targetCard)rangeCard=targetCard.GetComponentInChildren<TMP_Text>(true);
            restore.Add(delegate{
                if(rangeLabel && originalRange!=null && rangeLabel.text==mapRange)rangeLabel.text=originalRange;
                if(rangeCard && cardSource!=null && rangeCard.text==cardShown)rangeCard.text=cardSource;
            });
        }
        void RefreshRangeLabels(){
            if(rangeLabel){
                if(rangeLabel.text!=mapRange)originalRange=rangeLabel.text;
                string value=ScaleLabel(Page.RangeState);
                if(rangeLabel.text!=value)rangeLabel.text=value;
            }
            if(!rangeCard)return;
            string source=rangeCard.text;
            if(source==cardShown && cardSource!=null)source=cardSource;
            if(DisplayUnits.Metric){
                if(source!=rangeCard.text)rangeCard.text=source;
                cardShown=cardSource=null;
                return;
            }
            if(source!=cardSource){
                cardShown=cardSource=source;
                int start=string.IsNullOrEmpty(source)?-1:source.IndexOf("\nRNG ",StringComparison.Ordinal);
                if(start>=0 && source.EndsWith(" km",StringComparison.Ordinal))
                    cardShown=source.Substring(0,start+5)+DisplayUnits.Coarse(source.Substring(start+5));
            }
            if(rangeCard.text!=cardShown)rangeCard.text=cardShown;
        }
        string closure="VC --";
        int lastClosure=int.MinValue;
        public string MapStatus {get{return !MapRequested?"":!wideTerrain?" (legacy TSD fallback)":rotor?" (wide terrain)":" (09B)";}}

        bool CanFitMap(){
            var clip=Page.Root.Find("ScopeClip") as RectTransform;
            var view=Page.Root.Find("View") as RectTransform;
            if(!clip || !view || !clip.GetComponent<Image>() || !clip.GetComponent<Mask>() ||
               !clip.Find("TerrainRot/Terrain") || w<220 || h<160)return false;
            if(rotor)return true;
            var card=Page.Root.Find("TgtInfo");
            if(!card || !view.Find("Rose"))return false;
            nativeCard=card.GetComponentInChildren<TextMeshProUGUI>(true);
            return nativeCard;
        }

        void HideMapPart(Transform part){
            if(!part)return;
            Vector3 scale=part.localScale;
            restore.Add(delegate{if(part)part.localScale=scale;});
            part.localScale=Vector3.zero;
        }
        void MapInk(Graphic graphic,Color ink){
            if(!graphic)return;
            Color original=graphic.color;
            restore.Add(delegate{if(graphic)graphic.color=original;});
            graphic.color=ink;
        }

        void FitMap(float native){
            var root=Page.Root;
            var clip=(RectTransform)root.Find("ScopeClip");
            var image=clip.GetComponent<Image>();
            var sprite=image.sprite;
            var size=clip.sizeDelta;
            restore.Add(delegate{if(image){image.sprite=sprite;clip.sizeDelta=size;}});
            // A plain Image masks the full rectangle. Only change the viewport:
            // stretching TerrainRot itself would distort Ignus and its bearings.
            image.sprite=null;
            float factor=native/radius;
            float halfHeight=rotor?radius:Mathf.Min(cy-26,h-4-cy);
            clip.sizeDelta=new Vector2(w-8,halfHeight*2)*factor;
            nativeMapRadius=native;
            runwayTerrain=clip.Find("TerrainRot/Terrain") as RectTransform;
            if(DetailRequested){
                var terrain=clip.Find("TerrainRot/Terrain").GetComponent<Image>();
                if(terrain){
                    terrainDetail=new TerrainDetail(terrain);
                    var fill=root.Find("View/Effects/Coverage/Fill");
                    if(fill){
                        var renderer=fill.GetComponent<CanvasRenderer>();
                        if(renderer){
                            float alpha=renderer.GetAlpha();
                            renderer.SetAlpha(alpha*.8f);
                            restore.Add(delegate{if(renderer)renderer.SetAlpha(alpha);});
                        }
                    }
                    restore.Add(terrainDetail.Dispose);
                }
            }
            if(rotor)return;

            mapCard=new MapCard();
            var view=(RectTransform)root.Find("View");
            int order=view.GetSiblingIndex();
            restore.Add(delegate{
                if(view && root && view.parent==clip){
                    view.SetParent(root,false);
                    view.SetSiblingIndex(order);
                }
            });
            // Fit already applied the same scale and center to both objects.
            // Sharing the mask keeps contacts and effects out of the header.
            view.SetParent(clip,false);
            view.localScale=Vector3.one;
            view.anchoredPosition=Vector2.zero;
            HideMapPart(root.Find("RangeChip"));
            HideMapPart(root.Find("CompassRing"));
            HideMapPart(root.Find("Compass"));
            HideMapPart(targetCard);
            foreach(Transform child in view){
                if(child.name=="Radial" || child.name=="RangeRing" || child.GetComponent<TextMeshProUGUI>())
                    HideMapPart(child);
            }
            var rose=view.Find("Rose");
            foreach(RectTransform child in rose){
                if(child.name=="Tick"){
                    var p=child.anchoredPosition;
                    if(Mathf.Min(Mathf.Abs(p.x),Mathf.Abs(p.y))>1){HideMapPart(child);continue;}
                }
                MapInk(child.GetComponent<Graphic>(),Panel.Dim);
            }
            var ownship=view.Find("Ownship");
            if(ownship)MapInk(ownship.GetComponent<Graphic>(),Panel.Green);
            grid=Panel.Create(clip,null,"TSD Grid",Vector2.zero,new Vector2(w,h)*factor,w,h);
            grid.transform.SetSiblingIndex(view.GetSiblingIndex());
            grid.Begin();
            for(int i=1;i<=3;i++)grid.Arc(cx,h*.5f,radius*i*.25f,0,360,Panel.Edge,.85f);
            for(int i=0;i<120;i++)grid.Arc(cx,h*.5f,radius,i*3,i*3+1.75f,Panel.Dim,1);
            grid.End();
        }

        void Corner(int side,bool bottom,string first,string second,bool frames){
            float k=mapLayout.Scale;
            float x=cx+side*(cx-9*k);
            float dy=bottom?mapLayout.Near:-mapLayout.Far;
            float y=cy+dy;
            Color ink=bottom?G.Amber:Panel.Green;
            if(frames){
                float last=cx+side*mapLayout.Reach(dy);
                ui.Line(x,y,x,y+31*k,ink,1.35f);
                ui.Line(x,y,last,y,ink,1.35f);
                for(int i=1;i<=8;i++){
                    float d=dy+i*31*k/8;
                    float next=cx+side*mapLayout.Reach(d);
                    ui.Line(last,cy+d-31*k/8,next,cy+d,ink,1.35f);
                    last=next;
                }
            }
            var align=side>0?TextAlignmentOptions.Right:TextAlignmentOptions.Left;
            float left=side>0?x-65*k:x+5*k;
            ui.Text(left,y+10*k,60*k,Mathf.Min(13,86f/Mathf.Max(1,first.Length))*k,first,ink,align);
            ui.Text(left,y+25*k,60*k,Mathf.Min(11,86f/Mathf.Max(1,second.Length))*k,second,Panel.Dim,align);
        }

        void DrawMap(Aircraft ac,FlightSample f,bool frames){
            HeaderPair(f.LoadText,f.PeakText,Panel.Green,Panel.Dim);
            if(!f.MissileAlert)ui.Center(cx,12,BannerHalf*1.22f,Mathf.Min(11,BannerHalf*.26f),"HDG UP",Cyan);
            Vector3 nose=ac.transform.forward;
            string heading=Bearing(Mathf.Atan2(nose.x,nose.z)*Mathf.Rad2Deg);
            int height=Mathf.RoundToInt(DisplayUnits.Alt(f.Position.Altitude(ac)));
            float km=Page.RangeState;
            Corner(-1,false,heading,ac.rb?indicated.WithUnit(Mathf.RoundToInt(IndicatedSpeed(ac)),DisplayUnits.Speed):"--",frames);
            Corner(1,false,ScaleLabel(km),altitude.WithUnit(height,DisplayUnits.Height),frames);
            bool selected=targetCard && targetCard.gameObject.activeSelf && nativeCard &&
                          CombatHUD.i!=null && CombatHUD.i.HasTargets;
            mapCard.Read(selected?nativeCard.text:null);
            DrawTracks(ac,nose,km,selected);
            int vc=int.MinValue;
            if(selected && ac.rb && contacts!=null && mapCard.Range!="--"){
                var targets=CombatHUD.i.GetTargetList();
                if(targets!=null && targets.Count>0)foreach(var c in contacts){
                    if(c.Unit!=targets[0] || !c.Live || c.PassiveFix || c.Unlocated || !c.HasVelocity)continue;
                    Vector3 delta=c.WorldPos-ac.transform.position;
                    delta.y=0;
                    if(delta.sqrMagnitude>1)
                        vc=Mathf.RoundToInt(DisplayUnits.Air(Vector3.Dot(ac.rb.linearVelocity-c.Velocity,delta.normalized)));
                    break;
                }
            }
            if(vc!=lastClosure){
                closure=vc==int.MinValue?"VC --":"VC "+vc.ToString("+0;-0;0");
                lastClosure=vc;
            }
            Corner(-1,true,mapCard.Name,mapCard.Range,frames);
            Corner(1,true,mapCard.Bearing,closure,frames);
        }
    }
}
