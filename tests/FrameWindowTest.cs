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
        Console.WriteLine("Frame summaries: baseline, focus, zoom, slow frames and zero allocations between reports passed");
    }
}
