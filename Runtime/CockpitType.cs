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

        // The native button grid and its nested label grid have different cell
        // sizes. Use the actual button face, in its own axes even on rotated glass.
        sealed class StatusLabel
        {
            public readonly TMP_Text Text;
            readonly RectTransform frame;
            readonly float size,spacing;
            readonly bool auto;
            readonly TextAlignmentOptions alignment;
            readonly TextWrappingModes wrap;
            readonly TextOverflowModes overflow;
            readonly Vector4 margin;
            public StatusLabel(TMP_Text t,RectTransform box){
                Text=t;frame=box;
                size=t.fontSize;spacing=t.characterSpacing;auto=t.enableAutoSizing;
                alignment=t.alignment;wrap=t.textWrappingMode;overflow=t.overflowMode;margin=t.margin;
            }
            public void Fit(){
                if(!frame)return;
                Rect box=frame.rect;
                if(box.width<4 || box.height<4)return;
                // Widest three-character state (GUN) is 2.05 em in Chakra.
                // Reserve space on both sides and keep a uniform size across modes.
                float fitted=Mathf.Min(size,Mathf.Min(box.width*.42f,box.height*.80f));
                if(Text.enableAutoSizing)Text.enableAutoSizing=false;
                if(Text.fontSize!=fitted)Text.fontSize=fitted;
                if(Text.characterSpacing!=0)Text.characterSpacing=0;
                if(Text.margin!=Vector4.zero)Text.margin=Vector4.zero;
                if(Text.alignment!=TextAlignmentOptions.Midline)Text.alignment=TextAlignmentOptions.Midline;
                if(Text.textWrappingMode!=TextWrappingModes.NoWrap)Text.textWrappingMode=TextWrappingModes.NoWrap;
                if(Text.overflowMode!=TextOverflowModes.Overflow)Text.overflowMode=TextOverflowModes.Overflow;
            }
            public void Restore(){
                if(!Text)return;
                Text.fontSize=size;Text.characterSpacing=spacing;Text.enableAutoSizing=auto;
                Text.alignment=alignment;Text.textWrappingMode=wrap;Text.overflowMode=overflow;Text.margin=margin;
            }
        }
        readonly List<StatusLabel> status=new List<StatusLabel>();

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
                for(int i=status.Count-1;i>=0;i--){
                    if(!status[i].Text)status.RemoveAt(i);
                    else status[i].Fit();
                }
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
                if(!saved.ContainsKey(text)){
                    var box=text.transform.parent as RectTransform;
                    if(box && box.parent && box.parent.GetComponent<SystemIcons>())
                        status.Add(new StatusLabel(text,box));
                }
                saved[text]=new Original { Font=text.font,Material=text.fontSharedMaterial };
                text.font=face;
                text.fontSharedMaterial=face.material;
            }
            labels.Clear();
        }

        public void Restore()
        {
            foreach(var label in status)label.Restore();
            status.Clear();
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
