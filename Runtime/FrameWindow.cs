using System;
using System.Globalization;

namespace CnoExtensions
{
    // Keep a fixed buffer. Only sort and format when closing a window.
    sealed class FrameWindow
    {
        readonly long[] intervals=new long[8192];
        readonly long frequency;
        long start,previous,work,peak,refresh;
        int frames,updates,slow;
        string profile;
        int mode;
        float range;

        public FrameWindow(long ticksPerSecond){frequency=ticksPerSecond;}

        public string Record(long now,long elapsed,bool updated,string name,int layout,float km){
            string result=null;
            if(name!=profile || layout!=mode || km!=range){
                result=Finish();
                profile=name;mode=layout;range=km;
                previous=start=now;
                return result;
            }
            if(name==null)return null;
            long delta=now-previous;
            previous=now;
            intervals[frames++]=delta;
            if(delta*30>frequency)slow++;
            work+=elapsed;
            if(elapsed>peak)peak=elapsed;
            if(updated){updates++;refresh+=elapsed;}
            if(now-start>=15*frequency || frames==intervals.Length){
                result=Finish();
                start=now;
            }
            return result;
        }

        string Finish(){
            long duration=previous-start;
            string result=null;
            if(frames>=100 && duration>=frequency*5){
                Array.Sort(intervals,0,frames);
                int count=(frames+99)/100;
                long worst=0;
                for(int i=frames-count;i<frames;i++)worst+=intervals[i];
                double us=1000000.0/frequency;
                result=string.Format(CultureInfo.InvariantCulture,
                    "Perf {0} layout={1} range={2}km seconds={3:F2} frames={4} fps={5:F1} low1={6:F1} p99_ms={7:F2} over33={8} plugin_us={9:F1} refresh_us={10:F1} peak_us={11:F1}",
                    profile,mode,range,(double)duration/frequency,frames,(double)frames*frequency/duration,
                    (double)count*frequency/worst,intervals[frames-1-frames/100]*us/1000,slow,
                    work*us/frames,updates==0?0:refresh*us/updates,peak*us);
            }
            frames=updates=slow=0;
            work=peak=refresh=0;
            return result;
        }
    }
}
