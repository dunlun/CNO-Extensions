using System;
using System.Collections.Generic;

namespace CnoExtensions
{
    // Positions already reported by CNO take priority over signal-only returns.
    sealed class WarningBearings
    {
        struct Contact : IComparable<Contact>
        {
            public float Angle,Rank;
            public bool SignalOnly;
            public int CompareTo(Contact other){
                int order=SignalOnly.CompareTo(other.SignalOnly);
                if(order==0)order=Rank.CompareTo(other.Rank);
                return order!=0?order:Angle.CompareTo(other.Angle);
            }
        }
        readonly List<Contact> contacts=new List<Contact>(16);
        readonly float[] angles=new float[16];
        public int Count {get;private set;}
        public float this[int i]{get{return angles[i];}}
        public void Clear(){contacts.Clear();Count=0;}
        public void Add(float angle,float rank,bool signalOnly){
            if(float.IsNaN(angle)||float.IsInfinity(angle)||float.IsNaN(rank)||float.IsInfinity(rank))return;
            contacts.Add(new Contact{Angle=(angle%360+360)%360,Rank=rank,SignalOnly=signalOnly});
        }
        public void Select(){
            contacts.Sort();
            Count=0;
            foreach(var item in contacts){
                bool clear=true;
                for(int i=0;i<Count;i++){
                    float d=Math.Abs(angles[i]-item.Angle);
                    if(d<12 || d>348){clear=false;break;}
                }
                if(clear)angles[Count++]=item.Angle;
                if(Count==angles.Length)break;
            }
        }
    }
}
