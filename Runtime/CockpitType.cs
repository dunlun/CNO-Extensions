using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace CnoExtensions
{
    // Limit changes to this aircraft's display canvases. PortalMFD creates
    // new labels on page changes and when new contacts enter the scope.
    internal sealed class CockpitType
    {
        struct Original
        {
            public TMP_FontAsset Font;
            public Material Material;
        }

        readonly Dictionary<TMP_Text,Original> saved=new Dictionary<TMP_Text,Original>();
        readonly List<TMP_Text> labels=new List<TMP_Text>();
        readonly List<TMP_Text> dead=new List<TMP_Text>();
        TMP_FontAsset face;
        public TMP_FontAsset Face { get {return failed?null:face;} }
        public bool Applied { get {return saved.Count!=0;} }
        bool failed;

        public void Apply(Canvas pilot,Transform crew,TMP_FontAsset fallback,string dll,ManualLogSource log)
        {
            if(failed || !pilot)return;
            try{
                if(!face){
                    string path=Path.Combine(Path.GetDirectoryName(dll),"ChakraPetch-SemiBold.ttf");
                    if(!File.Exists(path))throw new FileNotFoundException("Missing "+path);
                    face=TMP_FontAsset.CreateFontAsset(path,0,72,8,GlyphRenderMode.SDFAA,1024,1024);
                    if(!face || !face.material)throw new Exception("TextMeshPro could not load Chakra Petch");
                    face.name="CNO Extensions Chakra Petch SemiBold";
                    string core="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789°%+-.:/";
                    if(!face.TryAddCharacters(core))throw new Exception("Cockpit glyphs unavailable");
                    face.TryAddCharacters(" !\"#$&'()*,;<=>?@[\\]^_`{|}~−±×·→←▲▼∞");
                    face.fallbackFontAssetTable=new List<TMP_FontAsset>();
                    log.LogInfo("Cockpit font ready: Chakra Petch SemiBold");
                }
                var fonts=face.fallbackFontAssetTable;
                if(fonts.Count!=1 || fonts[0]!=fallback){
                    fonts.Clear();
                    if(fallback && fallback!=face)fonts.Add(fallback);
                }
                Scan(pilot.transform);
                if(crew)Scan(crew);
                foreach(var text in saved.Keys)if(!text)dead.Add(text);
                foreach(var text in dead)saved.Remove(text);
                dead.Clear();
            }catch(Exception e){
                failed=true;
                log.LogWarning("Keeping original cockpit fonts: "+e.Message);
                Restore();
            }
        }

        void Scan(Transform root)
        {
            labels.Clear();
            root.GetComponentsInChildren<TMP_Text>(false,labels);
            foreach(var text in labels){
                if(!text || text.font==face || !text.font)continue;
                saved[text]=new Original { Font=text.font,Material=text.fontSharedMaterial };
                text.font=face;
                text.fontSharedMaterial=face.material;
            }
            labels.Clear();
        }

        public void Restore()
        {
            foreach(var entry in saved){
                var text=entry.Key;
                if(!text || text.font!=face || !entry.Value.Font)continue;
                text.font=entry.Value.Font;
                if(entry.Value.Material)text.fontSharedMaterial=entry.Value.Material;
            }
            saved.Clear();
            labels.Clear();
            dead.Clear();
            if(face && face.fallbackFontAssetTable!=null)face.fallbackFontAssetTable.Clear();
        }

        public void Release()
        {
            Restore();
            if(face)UnityEngine.Object.Destroy(face);
            face=null;
            failed=false;
        }
    }
}
