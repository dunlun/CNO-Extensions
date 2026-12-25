using UnityEngine;
using UnityEngine.UI;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // CNO owns the terrain transform (position, heading, map extent and zoom)
    // and its GameObject visibility. Substitute only the visible graphic.
    sealed class TerrainDetail
    {
        readonly Image original;
        Image detail;
        bool substituted;

        public TerrainDetail(Image terrain){original=terrain;}

        public void Refresh(){
            if(!original || !original.gameObject.activeInHierarchy)return;
            var level=LevelInfo.i;
            var map=level?level.LoadedMapSettings:null;
            Display(map?map.MapImage:null);
        }

        void Display(Sprite source){
            // Borrow the game's sprite, including its original UVs. Never change
            // texture filtering, allocate a map copy or read pixels back.
            if(!source || !source.texture || (!substituted && !original.enabled)){
                Restore();
                return;
            }
            if(!detail){
                var rect=G.Stretch("CNOX_TerrainDetail",original.transform,0);
                detail=G.AddImage(rect,new Color32(54,199,123,185),null);
                detail.raycastTarget=false;
            }
            if(detail.sprite!=source)detail.sprite=source;
            if(!detail.enabled)detail.enabled=true;
            if(original.enabled)original.enabled=false;
            substituted=true;
        }

        void Restore(){
            if(detail && detail.enabled)detail.enabled=false;
            if(substituted && original)original.enabled=true;
            substituted=false;
        }

        public void Dispose(){
            Restore();
            if(detail)Object.Destroy(detail.gameObject);
            detail=null;
        }
    }
}
