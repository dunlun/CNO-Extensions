using System;

namespace CnoExtensions
{
    // Rotor instruments use 340 units across. Native title and status chips
    // stay in page units, so convert the header's vertical coordinates once.
    struct FleetLayout
    {
        public readonly float Center,Radius,Outer,HeaderY,HeaderTop,HeaderBottom;
        public readonly bool Compact;
        public FleetLayout(int model,bool receiver,float w,float h,float cx,float native,float offsetY,float units){
            bool rotor=model>=Fleet.Ibis;
            Compact=w/h<1.2f;
            HeaderY=12/units;
            HeaderTop=2/units;
            HeaderBottom=MapLayout.HeaderBottom/units;
            if(rotor){
                bool vl=model==Fleet.Tarantula,uh=model==Fleet.Ibis;
                Center=receiver?(vl?(h+24)/2:uh?183:162):vl?(h-4)/2:146;
                Radius=receiver?(vl?(h-40)/2:uh?147:126):vl?(h-76)/2:109;
                Outer=Radius+5;
                return;
            }
            if(!Compact && receiver){
                var map=new MapLayout(w,h);
                Center=map.Center;
                Radius=map.ReceiverRadius;
            }else{
                Center=Compact?h*.476f:h/2-offsetY;
                Radius=Compact?Math.Min(h*.297f,(cx-57)/1.07f):Math.Min(native,cx-72);
            }
            Outer=Radius+Math.Min(9,Radius*.07f);
        }
    }

    struct BomberLayout
    {
        public readonly bool Left,Right;
        public BomberLayout(bool left,bool right,bool splitLeft,bool splitRight){
            // Only mirror the opposite rack when this side has no equipment.
            Left=left || (!splitLeft && right);
            Right=right || (!splitRight && left);
        }
    }

    struct StationLayout
    {
        // FS-20 Rear.png lower contour, measured in 285 x 148 page units.
        // Use the physical mount X so empty stations and odd counts stay aligned.
        public static float VortexRoot(float localX){
            float x=Math.Abs(localX);
            if(x<=22)return 65;
            if(x<=31)return 65-(x-22)*.92f;
            if(x<=49)return 56.72f-(x-31)*.43f;
            return 48.98f+(x-49)*.01f;
        }
        public readonly float Pitch,Size;
        public readonly bool Stagger;
        public StationLayout(int count,bool portrait,bool revoker,float diagramScale){
            Pitch=Math.Min(38,176f/Math.Max(count,1));
            float spacing=Pitch*diagramScale;
            Stagger=spacing<15.5f;
            float step=spacing*(Stagger?2:1);
            Size=Math.Min(Stagger?.59f:.84f,step/(revoker?24f:26f));
            if(portrait){
                // Brackets extend 11 units horizontally and 13 vertically.
                // Leave room for both 1.2-unit strokes and a visible gap.
                Size=Math.Min(Size*1.22f,(step-2.2f)/22);
                if(Stagger)Size=Math.Min(Size,(18-2.2f)/26);
            }
        }
    }
}
