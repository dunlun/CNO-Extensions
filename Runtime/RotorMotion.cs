using UnityEngine;

namespace CnoExtensions
{
    // Shared by both outer TSDs and the UH-90 lower receiver readouts.
    sealed class RotorMotion
    {
        public bool Ready,Cruising,Available;
        public float Speed;
        public Vector2 Drift;
        public Vector3 Velocity;
        public string Heading,Altitude,Vertical,GroundSpeed;

        public void Read(Aircraft ac){
            if(Ready)return;
            var body=ac.rb;
            Available=body;
            Velocity=body?body.linearVelocity:default(Vector3);
            Vector3 nose=ac.transform.forward;
            Vector2 forward=new Vector2(nose.x,nose.z).normalized;
            Vector2 ground=new Vector2(Velocity.x,Velocity.z)*1.94384f;
            Speed=ground.magnitude;
            if(Speed>12)Cruising=true;
            if(Speed<9)Cruising=false;
            Drift=new Vector2(ground.x*forward.y-ground.y*forward.x,Vector2.Dot(ground,forward));
            Heading="HDG "+FlightSample.Bearing(Mathf.Atan2(nose.x,nose.z)*Mathf.Rad2Deg);
            Altitude=Instruments.F(DisplayUnits.Alt(ac.radarAlt),"0");
            Vertical=body?DisplayUnits.Vertical(Velocity.y):"--";
            GroundSpeed=body?"GS "+Instruments.F(DisplayUnits.FromKnots(Speed),"0"):"GS --";
            Ready=true;
        }
    }
}
