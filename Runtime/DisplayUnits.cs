using System;
using System.Globalization;

namespace CnoExtensions
{
    // Keep flight calculations, thresholds and native zoom in their original units.
    static class DisplayUnits
    {
        public static bool Metric {get{return PlayerSettings.unitSystem==PlayerSettings.UnitSystem.Metric;}}
        public static string Speed {get{return Metric?" KM/H":" KT";}}
        public static string Height {get{return Metric?" M":" FT";}}
        public static string Rate {get{return Metric?" M/S":" FPM";}}
        public static string Range {get{return Metric?" KM":" NM";}}
        public static float Air(float ms){return ms*(Metric?3.6f:1.94384f);}
        public static float FromKnots(float kt){return Metric?kt*1.852f:kt;}
        public static float Alt(float m){return Metric?m:m*3.28084f;}
        public static string Vertical(float ms){
            return Metric?Instruments.F(ms,Math.Abs(ms)<10?"+0.0;-0.0;0.0":"+0;-0;0"):
                Instruments.F(ms*196.8504f,"+0;-0;0");
        }
        public static string Distance(float km,bool scale=false){
            return Instruments.F(Metric?km:km/1.852f,Metric&&scale?"0":"0.0")+Range;
        }
        // CNO formats precise ranges itself. Only convert the rounded low-tier
        // string, preserving the original precision and upper-bound marker.
        public static string Coarse(string value){
            if(Metric || value.Length<5 || (value[0]!='~' && value[0]!='<') ||
               !value.EndsWith(" km",StringComparison.Ordinal))return value;
            int km;
            if(!int.TryParse(value.Substring(1,value.Length-4),NumberStyles.None,CultureInfo.InvariantCulture,out km))return value;
            return value.Substring(0,1)+Distance(km);
        }
    }
}
