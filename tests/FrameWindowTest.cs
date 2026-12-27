using System;
using CnoExtensions;
class FrameWindowTest {
    static void Check(bool ok){if(!ok)throw new Exception("Frame window regression");}
    static void Main(){
        var w=new FrameWindow(1000000);
        long time=1;
        w.Record(time,0,false,"FS-12",33,40);
        long start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=1;i<1500;i++){
            w.Timer.Begin(time);
            w.Timer.Mark("control",time+5);
            Check(w.Record(time+=10000,i%10==0?100:10,i%10==0,"FS-12",33,40)==null);
        }
        Check(start==GC.GetAllocatedBytesForCurrentThread());
        var line=w.Record(time+=10000,100,true,"FS-12",33,40);
        Check(line.Contains("frames=1500 fps=100.0 low1=100.0 p99_ms=10.00 over33=0 plugin_us=19.0 refresh_us=100.0 peak_us=100.0"));
        Check(w.Record(time+=10000,0,false,null,33,40)==null);
        Check(w.Record(time+=60000000,0,false,"FS-12",-1,0)==null);
        for(int i=0;i<500;i++)w.Record(time+=i<5?50000:10000,1,false,"FS-12",-1,0);
        line=w.Record(time+=10000,0,false,"FS-12",33,40);
        Check(line.Contains("layout=-1") && line.Contains("low1=20.0 p99_ms=10.00 over33=5"));
        Check(w.Record(time+=10000,0,false,"FS-12",33,20)==null);
        Check(w.Record(time+=10000,0,false,"FS-12",-2,0)==null);
        for(int i=0;i<600;i++)w.Record(time+=10000,1,false,"FS-12",-2,0);
        line=w.Record(time+=10000,0,false,"FS-12",-1,0);
        Check(line.Contains("layout=-2") && line.Contains("frames=600"));
        Check(line.Contains("rx_samples=0 emitters_max=-1"));
        var hot=new DisplayLoad{Receiver=true,Emitters=101,Tracks=8,Missiles=3,Warning=true,Copilot=true,Popup=true,TerrainKiB=76458};
        var quiet=new DisplayLoad{Receiver=true,Emitters=1,Copilot=true,TerrainKiB=43690};
        w.Record(time+=10000,0,false,"SFB-81",33,40);
        for(int i=0;i<600;i++){
            bool busy=i%20==0;
            w.Record(time+=10000,busy?240:120,i%10==0,"SFB-81",33,40,busy?hot:quiet);
        }
        line=w.Record(time+=10000,0,false,"VL-49",67,-1);
        Check(line.Contains("rx_samples=60 emitters_max=101 tracks_max=8 missiles_max=3 warnings=30 busy=30 busy_us=240.0 quiet_us=120.0 copilot=60 popup=30"));
        Check(line.Contains("terrain_KiB=43690"));
        for(int i=0;i<600;i++)w.Record(time+=10000,120,i%10==0,"VL-49",67,-1);
        line=w.Record(time+=10000,0,false,"VL-49",67,40);
        Check(line.Contains("layout=67 range=-1km") && line.Contains("rx_samples=0 emitters_max=-1 tracks_max=-1 missiles_max=-1 warnings=0 busy=0 busy_us=-1.0 quiet_us=-1.0 copilot=0 popup=0"));
        for(int i=0;i<600;i++){
            time+=i==31?18400:10000;
            w.Timer.Begin(time);
            w.Timer.Mark("setup",time+10);
            w.Timer.Mark(i==30?"stores":"tsd",time+(i==30?9200:20));
            w.Record(time,i==30?9500:i==10?2000:20,i%10==0,"VL-49",67,40);
        }
        line=w.Record(time+=10000,0,false,"FS-12",33,40);
        Check(line.Contains("spikes_2ms=2 peak_stage=stores stage_us=9190.0 peak_refresh=1 following_ms=18.40"));
        for(int i=0;i<1500;i++){
            w.Timer.Begin(time);
            w.Timer.Mark("hmd_frame",time+i);
            line=w.Record(time+=10000,i,false,"FS-12",33,40);
        }
        Check(line.Contains("spikes_2ms=0 peak_stage=hmd_frame stage_us=1499.0 peak_refresh=0 following_ms=-1.00"));
        for(int i=0;i<1500;i++){
            w.Timer.Begin(time);
            w.Timer.Mark("weapon_name",time+12);
            if(i==0){
                w.Timer.Resolved(time+112);w.Timer.Prepared(time+312);
                w.Timer.Projected(time+612);w.Timer.Warnings(time+1012);
            }
            if(i<4)w.Timer.Contacts(time+12+(i==0?2300:i*100),i==0||i==3);
            line=w.Record(time+=10000,i==0?2400:300,true,"FS-12",33,40);
        }
        Check(line.Contains("peak_stage=hmd_entry stage_us=2300.0"));
        Check(line.Contains("entry_resolve_us=100.0 entry_setup_us=200.0 entry_mask_us=300.0 entry_flight_us=400.0 entry_draw_us=1300.0"));
        Check(line.Contains("hmd_entries=2 entry_peak_us=2300.0 hmd_repeats=2 repeat_peak_us=200.0 repeat_us=150.0"));
        for(int i=0;i<1500;i++){
            w.Timer.Begin(time);
            line=w.Record(time+=10000,20,true,"FS-12",33,40);
        }
        Check(line.Contains("hmd_entries=0 entry_peak_us=0.0 hmd_repeats=0 repeat_peak_us=0.0 repeat_us=0.0"));
        Console.WriteLine("Frame summaries: baseline, focus, zoom, peak stages, following intervals and zero allocations between reports passed");
    }
}
