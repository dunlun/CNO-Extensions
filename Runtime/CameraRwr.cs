using System;
using CnoEvil.Components;
using TMPro;
using UnityEngine;
using PageId=CnoEvil.Config.CnoEvilConfig.PortalMFDPage;

namespace CnoExtensions
{
    // Keep CNO in control of the selected slot, automatic EOTS return and
    // camera lifetime. The temporary page inherits EOTS visibility and clipping.
    sealed class CameraRwr : IDisposable
    {
        PortalPage camera;
        PortalPageRwr page;
        Instruments instruments;
        TMP_Text title;
        bool visible;
        public bool Visible {get{return visible;}}

        void Hide(){
            if(!visible)return;
            visible=false;
            if(page!=null && page.Root)page.SetVisible(false);
            if(title && title.text=="RWR" && camera.Root && title.transform.IsChildOf(camera.Root.parent)){
                // A manual switch to the real RWR leaves EOTS in the same
                // hierarchy, hidden by CNO via CanvasGroup rather than SetActive.
                var group=camera.Root.GetComponent<CanvasGroup>();
                if(group && group.alpha>0)title.text="EOTS";
            }
            title=null;
        }

        public void Dispose(){
            Hide();
            if(instruments!=null)instruments.Dispose();
            if(page!=null){
                page.Dispose();
                if(page.Root)UnityEngine.Object.Destroy(page.Root.gameObject);
            }
            instruments=null;page=null;camera=null;
        }

        // Cache one page for repeated alerts. No separate camera, texture or
        // warning scan. Rebuild only if the underlying page or its size changes.
        public bool Refresh(TacScreenPortalMFD host,PortalPage eots,int model,FlightSample flight,bool frames){
            if(!flight.MissileAlert || eots==null || !eots.Root || !eots.Root.gameObject.activeInHierarchy){
                Hide();return false;
            }
            bool build=camera!=eots || page==null || !page.Root || !instruments.Valid ||
                       page.Width!=eots.Width || page.Height!=eots.Height;
            if(build){
                Dispose();
                camera=eots;
                page=new PortalPageRwr();
                page.Create(host,PageId.RWR,eots.Root,eots.Width,eots.Height);
                instruments=new Instruments(host,page,model);
            }
            if(!visible){
                visible=true;
                page.Root.SetAsLastSibling();
                page.SetVisible(true);
                page.OnShow();
            }
            // CNO refreshes its own badge on page changes. Never overwrite
            // another selection when the user cycles away during a warning.
            if(!title || !title.transform.IsChildOf(eots.Root.parent)){
                var label=eots.Root.parent.Find("Title/Label");
                title=label?label.GetComponent<TMP_Text>():null;
            }
            if(title && title.text=="EOTS")title.text="RWR";
            page.Tick(Time.time);
            page.FrameTick();
            instruments.Refresh(host.Aircraft,flight,frames);
            return build;
        }
    }
}
