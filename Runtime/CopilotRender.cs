using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CnoExtensions
{
    // The cockpit mesh keeps sampling the same RenderTexture between updates.
    // Use Unity's regular camera pass so Canvas and TMP changes are ready first.
    sealed class CopilotRender
    {
        readonly Camera camera;
        readonly RenderTexture target;
        bool pending,continuous,enabled;

        public CopilotRender(Camera camera,RenderTexture target){
            this.camera=camera;
            this.target=target;
            enabled=camera.enabled;
        }

        public void Request(bool limit){
            if(!camera || !target || camera.targetTexture!=target)
                throw new InvalidOperationException("copilot camera changed");
            if(!target.IsCreated() && !target.Create())
                throw new InvalidOperationException("copilot texture lost");
            continuous=!limit;
            pending=true;
        }

        public void Frame(){
            if(!pending && (continuous || !enabled))return;
            bool draw=continuous || (pending && OnDemandRendering.willCurrentFrameRender);
            if(draw!=enabled && camera)camera.enabled=draw;
            enabled=draw;
            if(draw)pending=false;
        }
    }
}
