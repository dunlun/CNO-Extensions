using System.Reflection;
using CnoEvil.Components;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace CnoExtensions
{
    // CNO owns the message, priority, material and flash cycle. Borrow only
    // the physical readout's position while it displays a missile warning.
    sealed class HmdWarning
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly FieldInfo Owner=typeof(FlightHUDEWIndicator).GetField("_aircraft",Flags);
        static readonly FieldInfo Physical=typeof(FlightHUDEWIndicator).GetField("_physicalText",Flags);
        FlightHUDEWIndicator indicator;
        TextMeshPro label;
        Vector3 home,placed;
        bool moved;

        void Restore(){
            if(moved && label && label.transform.localPosition==placed)
                label.transform.localPosition=home;
            moved=false;
        }
        public void Reset(){
            Restore();
            indicator=null;
            label=null;
        }
        public void Bind(Aircraft ac){
            var hud=FlightHud.i;
            if(!hud || Owner==null || Physical==null){Reset();return;}
            if(!indicator || indicator.gameObject!=hud.gameObject)
                indicator=hud.GetComponent<FlightHUDEWIndicator>();
            var next=indicator && (Owner.GetValue(indicator) as Aircraft)==ac
                ? Physical.GetValue(indicator) as TextMeshPro:null;
            if(next!=label)Restore();
            label=next;
        }
        public void Frame(Aircraft ac){
            if(!label || !indicator || !indicator.isActiveAndEnabled || !label.isActiveAndEnabled){
                Restore();return;
            }
            string s=label.text;
            if((s!="[ MISSILE ]" && s!="[ >> MISSILE << ]" &&
                s!="[ PITBULL ]" && s!="[ >> PITBULL << ]") ||
                !ac || !HmdContacts.Visible(ac) || Screen.height<=0){
                Restore();return;
            }
            var t=label.transform;
            // CNO may reapply its compass offset on a font or settings change.
            if(!moved || t.localPosition!=placed)home=t.localPosition;
            var camera=PhysicalHUDRoot.i.HUDOverlayCamera;
            float depth=camera.WorldToViewportPoint(t.position).z;
            if(!(depth>0) || float.IsInfinity(depth)){Restore();return;}
            // Match the former panel's (450,586) on its 900-square canvas.
            float scale=Mathf.Min(Screen.width/900f,Screen.height/1440f);
            t.position=camera.ViewportToWorldPoint(new Vector3(.5f,.5f-136f*scale/Screen.height,depth));
            placed=t.localPosition;
            moved=true;
        }
    }
}
