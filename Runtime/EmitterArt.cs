using UnityEngine;
using UnityEngine.UI;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // The native HUD textures have black RGB backgrounds and opaque alpha.
    // Reference them in place through the game's additive UI shader.
    sealed class EmitterArt
    {
        readonly Image[] images=new Image[8];
        Sprite aircraft,radar;
        Material additive;
        int used,previous;
        bool ready;

        static Sprite Radar<T>(System.Collections.Generic.List<T> defs) where T:UnitDefinition{
            if(defs!=null)foreach(var def in defs){
                if(!def)continue;
                var icon=def.hostileIcon;
                if(icon && icon.name=="hudIcon_radar_hostile")return icon;
            }
            return null;
        }
        public void Prepare(){
            if(ready)return;
            var assets=GameAssets.i;
            var book=Encyclopedia.i;
            if(!assets || !book)return;
            ready=true;
            var shader=Shader.Find("UI/AdditiveMasked");
            if(!shader || !shader.isSupported)return;
            additive=new Material(shader);
            aircraft=assets.aircraftSprite;
            radar=Radar(book.vehicles)??Radar(book.buildings)??Radar(book.otherUnits);
        }
        Image New(Panel panel){
            var image=G.Box("Emitter",panel.transform,new Vector2(.5f,.5f),Vector2.zero,Vector2.one*30,Color.white);
            image.raycastTarget=false;
            image.material=additive;
            image.enabled=false;
            return image;
        }
        public void Warm(Panel panel){
            if(!ready){Prepare();return;}
            if(!additive)return;
            for(int i=0;i<4;i++)if(!images[i]){images[i]=New(panel);return;}
        }
        public bool Draw(Panel panel,bool air,Vector2 pos,Color ink){
            Prepare();
            var sprite=air?aircraft:radar;
            if(!additive || !sprite)return false;
            var image=images[used];
            if(!image)images[used]=image=New(panel);
            used++;
            var rect=image.rectTransform;
            if(rect.parent!=panel.transform)rect.SetParent(panel.transform,false);
            if(image.sprite!=sprite){
                image.sprite=sprite;
                rect.sizeDelta=Vector2.one*(air?38:29);
            }
            // The ink in hudIcon_aircraft is centered at y=50 in a 128px sprite.
            Vector2 point=new Vector2(pos.x,-pos.y-(air?4:0));
            if(rect.anchoredPosition!=point)rect.anchoredPosition=point;
            if(image.color!=ink)image.color=ink;
            if(!image.enabled)image.enabled=true;
            return true;
        }
        public void End(){
            for(int i=used;i<previous;i++)if(images[i])images[i].enabled=false;
            previous=used;used=0;
        }
        public void Clear(){
            if(additive)Object.Destroy(additive);
            additive=null;aircraft=radar=null;ready=false;
            System.Array.Clear(images,0,images.Length);
            previous=used=0;
        }
    }
}
