using System;
using System.Collections.Generic;
using System.Reflection;

namespace CnoExtensions
{
    // A station can contain several cargo mounts. GetNextCargo is appropriate
    // for the active weapon readout, but not for identifying a particular bay.
    sealed class RotorCargo
    {
        static readonly FieldInfo Mount=typeof(Weapon).GetField("hardpoint",
            BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
        readonly Dictionary<Hardpoint,int> slots=new Dictionary<Hardpoint,int>();
        readonly string[] labels=new string[3];
        Aircraft owner;
        public bool Ready;
        public string Total {get;private set;}
        public string Combined {get{return labels[0];}}
        public string Forward {get{return labels[1];}}
        public string Aft {get{return labels[2];}}

        int Slot(Hardpoint hp){
            int index;
            if(!slots.TryGetValue(hp,out index)){
                string key=hp.transform.name;
                slots[hp]=index=key=="cargoBayMount"?0:key=="cargoBayMount_F"?1:key=="cargoBayMount_R"?2:-1;
            }
            return index;
        }

        public void Read(Aircraft ac,bool ibis){
            if(!ReferenceEquals(owner,ac)){
                slots.Clear();
                owner=ac;
            }else if(Ready)return;
            Ready=false;
            labels[0]=labels[1]=labels[2]="--";
            Total="--";
            if(ac.weaponStations==null)return;
            var manager=ac.weaponManager;
            if(ibis && manager && manager.hardpointSets!=null && Mount!=null){
                foreach(var set in manager.hardpointSets){
                    if(set==null || set.hardpoints==null)continue;
                    foreach(var hp in set.hardpoints){
                        if(hp==null || !hp.transform)continue;
                        int index=Slot(hp);
                        if(index>=0)labels[index]="EMPTY";
                    }
                }
            }
            int total=0;
            foreach(var station in ac.weaponStations){
                if(station==null || (!ibis && !station.Cargo))continue;
                foreach(var item in station.Weapons){
                    if(!item || !item.IsAttached())continue;
                    int count=station.Cargo?item.GetAmmoLoaded():item.GetAmmoTotal();
                    if(count<=0)continue;
                    if(station.Cargo)total+=count;
                    if(!ibis || Mount==null)continue;
                    var hp=Mount.GetValue(item) as Hardpoint;
                    if(hp==null || !hp.transform)continue;
                    int index=Slot(hp);
                    if(index<0 || labels[index]!="EMPTY")continue;
                    var cargo=item as UnitCargo;
                    string name=cargo && cargo.shownDefinition?cargo.shownDefinition.unitName:null;
                    labels[index]=station.Cargo?(string.IsNullOrEmpty(name)?"CARGO":name):RotorStores.Name(station);
                }
            }
            Total=FlightSample.Quantity(total);
            Ready=true;
        }
    }
}
