using UnityEngine;
using CnoEvil.Components;

namespace CnoExtensions
{
    sealed partial class Stores
    {
        readonly StripGlass glass;
        readonly Panel weaponLabel,quantityLabel;

        // Fit each logical region to its part of the existing cockpit atlas.
        // The inverse mapping on the glass restores the icon and text aspect.
        Panel StripPanel(TacScreenPortalMFD host,string label,float x,float y,float width,float logical){
            return Panel.Create(background,host.Font,label,new Vector2(x+width/2-914,y+25-97),
                                new Vector2(width,50),logical,70);
        }

        Transform StripTrim(TacScreenPortalMFD host){
            var cap=StripPanel(host,"EndCaps",961,14,49,70);
            cap.Begin();
            for(int i=0;i<3;i++){
                float x=26+i*12;
                cap.Line(x,60,x+16,44,Panel.Curve,2.6f);
            }
            cap.End();
            var picture=StripPanel(host,"Symbol",812,14,139,242);
            picture.Begin();
            for(int i=0;i<2;i++){
                float x=i*226+3;
                picture.Line(x,3,x,67,Panel.Curve,2);
                picture.Line(x+3,11,x+10,4,Panel.Green,2);
                picture.Line(x+3,20,x+10,13,Panel.Green,2);
            }
            picture.End();
            return picture.transform;
        }

        void StripLabels(string name,string ammo,Color ink){
            weaponLabel.Begin();
            weaponLabel.Center(109,15,200,19,"WEAPON",Panel.Dim);
            weaponLabel.Center(109,46,205,Mathf.Min(36,295f/Mathf.Max(1,name.Length)),name,ink);
            weaponLabel.End();
            quantityLabel.Begin();
            quantityLabel.Center(69.5f,15,126,19,"QTY",Panel.Dim);
            quantityLabel.Center(69.5f,47,126,Mathf.Min(42,183f/Mathf.Max(1,ammo.Length)),ammo,ink);
            quantityLabel.End();
        }

        void StripRack(int index,bool active,int count){
            float x=4+105*index;
            if(active)ui.Fill(x,3,99,64,Panel.Green);
            else Frame(x,3,99,64,count>0?Panel.Curve:Panel.Edge,2);
            ui.Center(x+49.5f,20,94,22,Groups[index],active?Panel.Dark:Panel.Dim);
            string value=count<0?"--":FlightSample.Quantity(count);
            ui.Center(x+49.5f,48,94,Mathf.Min(34,136f/value.Length),value,
                      active?Panel.Dark:count>0?Panel.Green:Panel.Dim);
        }
    }
}
