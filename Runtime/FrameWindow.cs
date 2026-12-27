using System;
using System.Globalization;

namespace CnoExtensions
{
    // Snapshot of counts already computed by the display pass.
    struct DisplayLoad
    {
        public bool Receiver,Warning,Copilot,Popup;
        public int Emitters,Tracks,Missiles,TerrainKiB;
    }

    struct StageTimer
    {
        long last;
        public long Longest;
        public long HmdTicks;
        public bool HmdEntry;
        public long Resolve,Setup,Mask,Flight;
        public void Resolved(long now){Resolve=now-last;}
        public void Prepared(long now){Setup=now-last-Resolve;}
        public void Projected(long now){Mask=now-last-Resolve-Setup;}
        public void Warnings(long now){Flight=now-last-Resolve-Setup-Mask;}
        public string Stage;
        public void Begin(long now){last=now;Longest=HmdTicks=Resolve=Setup=Mask=Flight=0;Stage=null;HmdEntry=false;}
        public void Contacts(long now,bool entering){
            HmdTicks=now-last;HmdEntry=entering;
            Mark(entering?"hmd_entry":"hmd_sample",now);
        }
        public void Mark(string stage,long now){
            if(now-last>Longest){Longest=now-last;Stage=stage;}
            last=now;
        }
    }

    // Keep a fixed buffer. Only sort and format when closing a window.
    sealed class FrameWindow
    {
        readonly long[] intervals=new long[8192];
        readonly long frequency;
        long start,previous,work,peak,refresh;
        public StageTimer Timer;
        StageTimer peakTimer,entryTimer;
        int spikes;
        long following;
        bool pending,peakRefresh;
        int frames,updates,slow;
        int samples,contacts,tracks,missiles,warningSamples,busy,crew,popups,terrainKiB;
        long busyWork,quietWork;
        int entries,repeats;
        long entryPeak,repeatPeak,repeatTotal;
        string profile;
        int mode;
        float range;

        public FrameWindow(long ticksPerSecond){frequency=ticksPerSecond;}

        public string Record(long now,long elapsed,bool updated,string name,int layout,float km,DisplayLoad load=default(DisplayLoad)){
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
            if(pending){following=delta;pending=false;}
            if(elapsed*500>=frequency)spikes++;
            if(elapsed>peak){
                peak=elapsed;peakTimer=Timer;peakRefresh=updated;
                following=0;pending=true;
            }
            if(updated){
                updates++;refresh+=elapsed;
                terrainKiB=load.TerrainKiB;
                if(layout>=0){
                    if(Timer.HmdTicks>0){
                        if(Timer.HmdEntry){
                            entries++;
                            if(Timer.HmdTicks>entryPeak){entryPeak=Timer.HmdTicks;entryTimer=Timer;}
                        }
                        else {repeats++;repeatPeak=Math.Max(repeatPeak,Timer.HmdTicks);repeatTotal+=Timer.HmdTicks;}
                    }
                    if(load.Copilot)crew++;
                    if(load.Popup)popups++;
                    if(load.Receiver){
                        samples++;
                        contacts=Math.Max(contacts,load.Emitters);
                        tracks=Math.Max(tracks,load.Tracks);
                        missiles=Math.Max(missiles,load.Missiles);
                        if(load.Warning)warningSamples++;
                        if(load.Warning || load.Tracks>0 || load.Missiles>0 || load.Emitters>=16){
                            busy++;busyWork+=elapsed;
                        }else quietWork+=elapsed;
                    }
                }
            }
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
                    "Perf {0} layout={1} range={2}km seconds={3:F2} frames={4} fps={5:F1} low1={6:F1} p99_ms={7:F2} over33={8} plugin_us={9:F1} refresh_us={10:F1} peak_us={11:F1}"+
                    " rx_samples={12} emitters_max={13} tracks_max={14} missiles_max={15} warnings={16} busy={17} busy_us={18:F1} quiet_us={19:F1} copilot={20} popup={21} terrain_KiB={22}"+
                    " spikes_2ms={23} peak_stage={24} stage_us={25:F1} peak_refresh={26} following_ms={27:F2}"+
                    " hmd_entries={28} entry_peak_us={29:F1} hmd_repeats={30} repeat_peak_us={31:F1} repeat_us={32:F1}"+
                    " entry_resolve_us={33:F1} entry_setup_us={34:F1} entry_mask_us={35:F1} entry_flight_us={36:F1} entry_draw_us={37:F1}",
                    profile,mode,range,(double)duration/frequency,frames,(double)frames*frequency/duration,
                    (double)count*frequency/worst,intervals[frames-1-frames/100]*us/1000,slow,
                    work*us/frames,updates==0?0:refresh*us/updates,peak*us,
                    samples,samples==0?-1:contacts,samples==0?-1:tracks,samples==0?-1:missiles,warningSamples,busy,
                    busy==0?-1:busyWork*us/busy,samples==busy?-1:quietWork*us/(samples-busy),crew,popups,terrainKiB,
                    spikes,peakTimer.Stage??"unknown",peakTimer.Longest*us,peakRefresh?1:0,following==0?-1:following*us/1000,
                    entries,entryPeak*us,repeats,repeatPeak*us,repeats==0?0:repeatTotal*us/repeats,
                    entryTimer.Resolve*us,entryTimer.Setup*us,entryTimer.Mask*us,entryTimer.Flight*us,
                    (entryPeak-entryTimer.Resolve-entryTimer.Setup-entryTimer.Mask-entryTimer.Flight)*us);
            }
            frames=updates=slow=0;
            work=peak=refresh=0;
            spikes=0;following=0;pending=peakRefresh=false;peakTimer=default(StageTimer);
            samples=contacts=tracks=missiles=warningSamples=busy=crew=popups=terrainKiB=0;
            busyWork=quietWork=0;
            entries=repeats=0;entryPeak=repeatPeak=repeatTotal=0;
            entryTimer=default(StageTimer);
            return result;
        }
    }
}
