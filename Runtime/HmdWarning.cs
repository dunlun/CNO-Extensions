using System;
using System.IO;
using NuclearOption.PhysicalHUD;
using UnityEngine;
using UnityEngine.UI;

namespace CnoExtensions
{
    sealed class HmdWarning
    {
        Canvas canvas;
        Texture2D sheet;
        RawImage banner;
        readonly RawImage[] markers=new RawImage[16];
        int shown;
        static readonly Color Red=new Color(1,.333f,.298f);
        static readonly Color Gold=new Color(1,.761f,.318f);

        RawImage Image(string name,Rect uv){
            var go=new GameObject(name,typeof(RectTransform),typeof(RawImage));
            go.transform.SetParent(canvas.transform,false);
            var image=go.GetComponent<RawImage>();
            image.raycastTarget=false;
            image.texture=sheet;
            image.uvRect=uv;
            return image;
        }

        void Create(){
            if(!sheet){
                using(var stream=typeof(HmdWarning).Assembly.GetManifestResourceStream("HmdWarning.png"))
                using(var reader=new BinaryReader(stream)){
                    sheet=new Texture2D(2,2,TextureFormat.RGBA32,true);
                    if(!ImageConversion.LoadImage(sheet,reader.ReadBytes((int)stream.Length),true) ||
                       sheet.width!=1024 || sheet.height!=512)throw new InvalidDataException("HMD warning artwork");
                    sheet.wrapMode=TextureWrapMode.Clamp;
                    sheet.filterMode=FilterMode.Trilinear;
                }
            }
            canvas=new GameObject("CNO HMD warnings",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=100;
            banner=Image("Alert",new Rect(.5f,.5f,.5f,.5f));
            shown=0;
        }

        public void Hide(){if(canvas && canvas.enabled)canvas.enabled=false;}
        public void Release(){
            Hide();
            if(canvas)UnityEngine.Object.Destroy(canvas.gameObject);
            if(sheet)UnityEngine.Object.Destroy(sheet);
            canvas=null;sheet=null;banner=null;shown=0;
            Array.Clear(markers,0,markers.Length);
        }
        public void Refresh(Aircraft ac,FlightSample flight){
            if(!flight.MissileAlert){Hide();return;}
            var root=PhysicalHUDRoot.i;
            if(!root || !root.isActiveAndEnabled || root.CurrentAircraft!=ac ||
               !root.HUDOverlayCamera || !root.HUDOverlayCamera.isActiveAndEnabled ||
               CameraStateManager.cameraMode!=CameraMode.cockpit || DynamicMap.mapMaximized ||
               !CameraStateManager.i || CameraStateManager.i.followingUnit!=ac){Hide();return;}
            if(!canvas)Create();
            canvas.enabled=true;
            float scale=Mathf.Min(Screen.height/1440f,Screen.width/1200f);
            Color red=Red,gold=Gold;
            red.a=gold.a=flight.Flash?1:.57f;
            banner.color=red;
            banner.uvRect=new Rect(.5f,flight.Incoming?.5f:0,.5f,.5f);
            banner.rectTransform.sizeDelta=new Vector2(512,256)*(scale/1.5f);
            banner.rectTransform.anchoredPosition=new Vector2(0,Screen.height*.5f-83*scale);
            int count=flight.Bearings.Count;
            for(int i=0;i<count;i++){
                var marker=markers[i];
                if(!marker)marker=markers[i]=Image("Missile",new Rect(0,0,.5f,1));
                marker.enabled=true;
                marker.color=i==0?red:gold;
                var rect=marker.rectTransform;
                float a=flight.Bearings[i];
                rect.sizeDelta=Vector2.one*(128*scale*(i==0?1:.85f));
                rect.localRotation=Quaternion.Euler(0,0,-a);
                rect.anchoredPosition=new Vector2(Mathf.Sin(a*Mathf.Deg2Rad),Mathf.Cos(a*Mathf.Deg2Rad))*(492*scale);
            }
            for(int i=count;i<shown;i++)markers[i].enabled=false;
            shown=count;
        }
    }
}
