using System;
using System.Reflection;
using UnityEngine;
using CnoEvil.Components;

namespace CnoExtensions
{
    internal static class Fleet
    {
        static readonly string[] Keys = {"cricket","trainer","VTOLTrainer","CAS1","fighter1",
            "smallFighter1","Multirole1","EW1","SFB","CargoJet1","fastBomber1"};
        public static readonly string[] Names = {"CI-22","T/A-30","VT-7","A-19","FS-12",
            "FS-20","KR-67","EW-25","SFB-81","C-75","AB-4"};
        public static int Identify(string key)
        {
            if(key=="VTOLTrainer1_tacscreen")return 2;
            for(int i=0;i<Keys.Length;i++)
                if(string.Equals(key,"tacScreen_"+Keys[i],StringComparison.OrdinalIgnoreCase))return i;
            return -1;
        }
        public static object Field(object obj,string name)
        {
            if(obj==null)return null;
            var field=obj.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance);
            return field==null?null:field.GetValue(obj);
        }
        public static Canvas CanvasOf(TacScreenPortalMFD host){return Field(host,"_canvas") as Canvas;}
        static Texture2D atlas;
        public static Texture2D Atlas()
        {
            if(atlas)return atlas;
            using(var stream=typeof(Fleet).Assembly.GetManifestResourceStream("Rear.png"))
            using(var reader=new System.IO.BinaryReader(stream))
            {
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,true);
                if(!ImageConversion.LoadImage(texture,reader.ReadBytes((int)stream.Length),true) ||
                    texture.width!=2560 || texture.height!=2400)
                {
                    UnityEngine.Object.Destroy(texture);
                    throw new InvalidOperationException("Invalid rear-view sheet");
                }
                texture.wrapMode=TextureWrapMode.Clamp;
                texture.filterMode=FilterMode.Trilinear;
                texture.mipMapBias=-.4f;
                return atlas=texture;
            }
        }
        public static void Release(){if(atlas)UnityEngine.Object.Destroy(atlas);atlas=null;}
    }
}
