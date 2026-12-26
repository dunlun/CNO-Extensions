using System.Reflection;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace CnoExtensions
{
    // Keep PhysicalWeaponIndicator in charge of the station's weaponIcon,
    // safety color, charge, ammo and visibility, including modded stations.
    sealed class HmdWeaponName
    {
        static readonly FieldInfo NameField=typeof(PhysicalWeaponIndicator).GetField("weaponNameText",
            BindingFlags.Instance|BindingFlags.NonPublic);
        PhysicalHUDRoot owner;
        TextMeshPro label;
        string original,applied;
        float size,retry;
        bool auto;
        public void Reset(){
            if(label && applied!=null){
                if(label.text==applied)label.text=original;
                label.fontSize=size;
                label.enableAutoSizing=auto;
            }
            original=applied=null;
            owner=null;label=null;retry=0;
        }
        public void Refresh(Aircraft ac){
            var root=PhysicalHUDRoot.i;
            if(owner!=root)Reset();
            if(!root || root.CurrentAircraft!=ac || NameField==null){Reset();return;}
            var station=ac.weaponManager?ac.weaponManager.currentWeaponStation:null;
            var info=station==null || station.Cargo?null:station.WeaponInfo;
            if(!info || string.IsNullOrEmpty(info.weaponName)){Reset();return;}
            if(!label){
                if(Time.unscaledTime<retry)return;
                owner=root;retry=Time.unscaledTime+1;
                var indicator=root.GetComponentInChildren<PhysicalWeaponIndicator>(true);
                if(!indicator)return;
                label=NameField.GetValue(indicator) as TextMeshPro;
                if(!label)return;
            }
            if(applied==info.weaponName && label.text==applied)return;
            if(label.text!=info.shortName || info.shortName==info.weaponName){
                if(applied!=null)Reset();
                return;
            }
            if(applied==null){size=label.fontSize;auto=label.enableAutoSizing;}
            original=label.text;applied=info.weaponName;
            label.enableAutoSizing=false;
            label.fontSize=size;
            float width=label.rectTransform.rect.width;
            float need=label.GetPreferredValues(applied,Mathf.Infinity,Mathf.Infinity).x;
            if(width>0 && need>width)label.fontSize=size*width/need;
            label.text=applied;
        }
    }
}
