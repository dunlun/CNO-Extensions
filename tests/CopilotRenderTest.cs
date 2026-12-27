using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering {
    static class OnDemandRendering {public static bool willCurrentFrameRender=true;}
}
namespace UnityEngine {
    class Object {public static implicit operator bool(Object o){return o!=null;}}
    class RenderTexture:Object {
        public bool valid=true,fail;
        public int creates;
        public bool IsCreated(){return valid;}
        public bool Create(){creates++;return valid=!fail;}
    }
    class Camera:Object {
        public RenderTexture targetTexture=new RenderTexture();
        public bool enabled;
    }
}
namespace CnoExtensions {
    static class Test {
        sealed class MockSeat:IDisposable {
            public static int created,disposed;
            public MockSeat(){created++;}
            public void Dispose(){disposed++;}
        }
        static void Check(bool ok){if(!ok)throw new Exception("Copilot render schedule");}
        static void Replay(int fps){
            var camera=new Camera();
            var render=new CopilotRender(camera,camera.targetTexture);
            int drawn=0,latest=-1,shown=-1;
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<60*fps;i++){
                if(i%(fps/10)==0){
                    latest=i;
                    render.Request(true);
                }
                render.Frame();
                if(camera.enabled){drawn++;shown=latest;}
                Check(shown==latest);
            }
            long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
            Check(drawn==600 && bytes==0 && camera.targetTexture.creates==0);
            Console.WriteLine("Copilot mock: {0} FPS, {1} of {2} frames scheduled, every display update retained, {3} bytes",fps,drawn,60*fps,bytes);
        }
        public static void Main(){
            var seat=new SeatSession<MockSeat>();
            foreach(int samples in new[]{183,278,294}){
                for(int i=0;i<samples;i++){
                    if(seat.CanAttach)seat.Begin();
                    Check(seat.Current!=null && MockSeat.created==MockSeat.disposed+1);
                }
                seat.Reset();
            }
            Check(MockSeat.created==3 && MockSeat.disposed==3);
            seat.Begin();seat.Fail();
            for(int i=0;i<1000;i++)Check(!seat.CanAttach && seat.Current==null);
            seat.Reset();Check(seat.CanAttach && MockSeat.disposed==4);
            var camera=new Camera();
            var target=camera.targetTexture;
            var render=new CopilotRender(camera,target);
            render.Frame();Check(!camera.enabled);
            OnDemandRendering.willCurrentFrameRender=false;
            render.Request(true);render.Frame();Check(!camera.enabled);
            render.Frame();Check(!camera.enabled);
            OnDemandRendering.willCurrentFrameRender=true;
            render.Frame();Check(camera.enabled);
            render.Request(true);render.Frame();Check(camera.enabled);
            render.Frame();Check(!camera.enabled);
            render.Request(false);
            for(int i=0;i<30;i++){render.Frame();Check(camera.enabled);}
            render.Request(true);render.Frame();Check(camera.enabled);
            render.Frame();Check(!camera.enabled);
            target.valid=false;
            render.Request(true);render.Frame();Check(camera.enabled && target.creates==1);
            target.valid=false;target.fail=true;
            try{render.Request(true);throw new Exception("lost texture");}catch(InvalidOperationException){}
            camera.targetTexture=null;
            try{render.Request(true);throw new Exception("missing target");}catch(InvalidOperationException){}
            Replay(10);Replay(30);Replay(60);Replay(100);Replay(120);
        }
    }
}
