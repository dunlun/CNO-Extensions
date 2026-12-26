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
        public float Offset(int model,int count,int slot){
            // Compass: spread the outer two pairs while keeping the bay centered.
            if(model==1 && count>=5 && count<=8){
                int pair=Math.Min(slot,count-1-slot);
                if(pair<2)return (slot<count/2?-1:1)*(pair==0?94:62);
            }
            return (slot-(count-1)*.5f)*Pitch;
        }
        // Lower edges measured on Rear.png in page units. X is the station
        // coordinate before applying the Revoker's horizontal artwork scale.
        public static float Root(int model,float localX,float y){
            float x=Math.Abs(localX);
            switch(model){
                case 0:
                    if(x<16)return Math.Min(108.5f,92+(16-x)*2.5f);
                    if(x<39)return 91.6f;
                    if(x<59)return 102+(x-40)*.14f;
                    // The tip of the tail boom can reach the station marker.
                    if(x<66)return Math.Min(115.5f,105+(x-59)*2.2f);
                    if(x<71.5f)return Math.Min(115.5f,117-(x-66)*4.7f);
                    return 79.8f;
                case 1:
                    if(x>=48)return 83-(x-62)/32;
                    if(x<30)return Math.Min(106,109-x*.17f);
                    if(x<32)return 106+(x-30)*4;
                    return Math.Max(98,114-(x-32)*1.34f);
                case 2:
                    // The main wing is above the sloping tailplane in rear view.
                    if(x>=38)return 88+(x-44)*.1f;
                    return x<=15?108:108-(x-15)*.4f;
                case 4:
                    if(x<16)return Math.Min(66,69-x*.38f);
                    if(x<30)return Math.Min(62,59+(30-x)*.6f);
                    return Math.Max(54,59-(x-30)*.22f);
                case 5:return VortexRoot(x);
                case 6:
                    if(x<10)return Math.Min(66.5f,64+(10-x)*.65f);
                    if(x<30)return 64+(x-10)*.075f;
                    if(x<44)return 65.5f-(x-30)*.32f;
                    if(x<57)return 61-(x-44)*.14f;
                    return 59.18f-(x-57)*.05f;
                default:return x<12?y+(float)Math.Sqrt(144-x*x):y+2-x*.023f;
            }
        }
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
