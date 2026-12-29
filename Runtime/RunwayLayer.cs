using System;
using UnityEngine;

namespace CnoExtensions
{
    sealed partial class Instruments
    {
        public RunwaySurvey Runways;
        RectTransform runwayTerrain;
        Panel runwayPanel;
        HybridLabels runwayMask;
        float runwayRange,retryRunways;

        void ReleaseRunways(){
            if(runwayPanel){
                runwayPanel.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(runwayPanel.gameObject);
                runwayPanel=null;
            }
        }

        HybridLabels RunwayMask(Vector2 heading,float scale){
            // DrawTracks has already placed the symbols, displaced labels and
            // compass. Reuse those exact reservations without moving any track.
            if(tracks!=null && tracks.Live.Count>0)return tracks.Layout;
            if(runwayMask==null)runwayMask=new HybridLabels();
            float halfHeight=rotor?radius:Mathf.Min(cy-26,h-4-cy);
            runwayMask.Begin(w*.5f,halfHeight);
            if(rotor){
                // Leave the two side columns including the hover drift cue clear.
                for(int sign=-1;sign<=1;sign+=2)
                    runwayMask.Reserve(new Vector2(sign*(w*.5f-31),0),31,halfHeight);
                runwayMask.Reserve(new Vector2(w*.5f-69,-outer*.66f),16,16);
            }
            Vector2 north=new Vector2(-heading.x,-heading.y)*(radius-13*scale);
            for(int i=0;i<4;i++){
                runwayMask.Reserve(north,6*scale,7*scale);
                north=new Vector2(-north.y,north.x);
            }
            if(mapSymbols!=null)foreach(var item in mapSymbols){
                if(!item.Root || !item.Root.gameObject.activeSelf)break;
                var pos=item.Root.anchoredPosition*scale;
                float pad=(item.Lock && item.Lock.gameObject.activeInHierarchy?10:6)*scale;
                runwayMask.Reserve(new Vector2(pos.x,-pos.y),pad,pad);
            }
            return runwayMask;
        }

        void DrawRunways(Aircraft ac,MapPosition position){
            if(Runways==null || !runwayTerrain){ReleaseRunways();return;}
            float now=Time.unscaledTime;
            if(now<retryRunways)return;
            try{
                float km=Page.RangeState;
                if(!runwayTerrain.gameObject.activeInHierarchy || !(km>=5 && km<=80)){
                    if(runwayPanel && runwayPanel.enabled)runwayPanel.enabled=false;
                    return;
                }
                var strips=Runways.Read(ac.NetworkHQ,now);
                if(strips.Count==0){
                    if(runwayPanel && runwayPanel.enabled)runwayPanel.enabled=false;
                    return;
                }
                float scale=radius/nativeMapRadius;
                // Child of the actual terrain rectangle: native masking, origin
                // correction and heading are inherited even on the copilot TSD.
                if(!runwayPanel)runwayPanel=Panel.Create(runwayTerrain,null,"Runways",Vector2.zero,
                    new Vector2(w,h)*(1/scale),w,h);
                var layer=runwayPanel.transform;
                if(layer.GetSiblingIndex()!=runwayTerrain.childCount-1)layer.SetAsLastSibling();
                var rotation=runwayTerrain.parent.localRotation;
                var heading=new Vector2(2*rotation.z*rotation.w,1-2*rotation.z*rotation.z);
                var shift=terrainDetail==null?runwayTerrain.anchoredPosition*scale:
                    position.Offset(ac,radius/(km*1000));
                shift.y=-shift.y;
                var mask=RunwayMask(heading,scale);
                runwayPanel.Begin();
                RunwayMap.Draw(runwayPanel,strips,mask,shift,heading,radius,km);
                runwayPanel.End();
                runwayRange=km;
                if(!runwayPanel.enabled)runwayPanel.enabled=true;
            }catch(Exception e){
                // An unavailable mission registry must never tear down the TSD.
                ReleaseRunways();
                Runways.Reset();
                retryRunways=now+5;
                Debug.LogWarning("CNO Extensions: runway layer unavailable: "+e.Message);
            }
        }
    }
}
