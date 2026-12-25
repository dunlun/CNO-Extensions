using System;
using CnoExtensions;
class FrameWindowTest {
    static void Check(bool ok){if(!ok)throw new Exception("Frame window regression");}
    static void Main(){
        var w=new FrameWindow(1000000);
        long time=1;
        w.Record(time,0,false,"FS-12",33,40);
        long start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=1;i<1500;i++)
            Check(w.Record(time+=10000,i%10==0?100:10,i%10==0,"FS-12",33,40)==null);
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
        Console.WriteLine("Frame summaries: baseline, focus, zoom, slow frames and zero allocations between reports passed");
    }
}
