using System.Globalization;
using UnityEngine;

namespace CnoExtensions
{
    // Both gauges share the local aircraft's existing five-second fuel sample
    // and one-second friendly base lookup. Time is simulation time.
    sealed class FuelPlan
    {
        public string Level="--",Flow="--",Hours="--",Margin="--";
        public float Minutes=float.NaN;
        public bool Low;
        Readout level,flow;
        public void Update(float level01,float kg,float burn,float metres,float speed,bool metric){
            Level=level01>=0 && level01<=1?level.WithUnit(Mathf.RoundToInt(level01*100),"%"):"--";
            Low=level01>=0 && level01<=.15f;
            Flow=Hours=Margin="--";
            Minutes=float.NaN;
            if(!(kg>=0 && kg<1e7f && burn>.0001f && burn<1e5f))return;
            Flow=flow.WithUnit(Mathf.RoundToInt(burn*(metric?60f:132.27736f)),metric?" KG/MIN":" LB/MIN");
            float minutes=kg/(burn*60);
            if(!(minutes<6000))return;
            int whole=(int)minutes;
            Hours=(whole/60).ToString(CultureInfo.InvariantCulture)+":"+(whole%60).ToString("00",CultureInfo.InvariantCulture);
            if(!(metres>=0 && metres<1e7f && speed>5 && speed<1e4f))return;
            Minutes=minutes-metres/(speed*60)-5;
            Margin=Minutes.ToString("+0.0;-0.0;0.0",CultureInfo.InvariantCulture)+" MIN";
        }
    }
}
