using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using CnoEvil.Components;

namespace CnoExtensions
{
    internal static class Fleet
    {
        static readonly string[] Keys = {"cricket","trainer","VTOLTrainer","CAS1","fighter1",
            "smallFighter1","Multirole1","EW1","SFB","CargoJet1","fastBomber1","UtilityHelo1","AttackHelo1","QuadVTOL1"};
        public static readonly string[] Names = {"CI-22","T/A-30","VT-7","A-19","FS-12",
            "FS-20","KR-67","EW-25","SFB-81","C-75","AB-4","UH-90","SAH-46","VL-49"};
        public const int Ibis=11,Chicane=12,Tarantula=13;
        public static int Identify(string key)
        {
            if(key=="VTOLTrainer1_tacscreen")return 2;
            for(int i=0;i<Keys.Length;i++)
                if(string.Equals(key,"tacScreen_"+Keys[i],StringComparison.OrdinalIgnoreCase))return i;
            return -1;
        }
        static readonly Dictionary<Type,Dictionary<string,FieldInfo>> fields=new Dictionary<Type,Dictionary<string,FieldInfo>>();
        public static object Field(object obj,string name)
        {
            if(obj==null)return null;
            Type type=obj.GetType();
            Dictionary<string,FieldInfo> map;
            if(!fields.TryGetValue(type,out map))fields[type]=map=new Dictionary<string,FieldInfo>();
            FieldInfo field;
            if(!map.TryGetValue(name,out field))
                map[name]=field=type.GetField(name,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance);
            return field==null?null:field.GetValue(obj);
        }
        public static Canvas CanvasOf(TacScreenPortalMFD host){return Field(host,"_canvas") as Canvas;}
        static Texture2D atlas,rotors;
        public static Texture2D Atlas(bool rotor=false)
        {
            if(rotor && rotors)return rotors;
            if(!rotor && atlas)return atlas;
            using(var stream=typeof(Fleet).Assembly.GetManifestResourceStream(rotor?"Rotor.png":"Rear.png"))
            using(var reader=new System.IO.BinaryReader(stream))
            {
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,true);
                if(!ImageConversion.LoadImage(texture,reader.ReadBytes((int)stream.Length),true) ||
                    texture.width!=(rotor?1200:2560) || texture.height!=(rotor?900:2400))
                {
                    UnityEngine.Object.Destroy(texture);
                    throw new InvalidOperationException("Invalid rear-view sheet");
                }
                texture.wrapMode=TextureWrapMode.Clamp;
                texture.filterMode=FilterMode.Trilinear;
                texture.mipMapBias=-.4f;
                if(rotor)return rotors=texture;
                return atlas=texture;
            }
        }
        public static void Release(){
            if(atlas)UnityEngine.Object.Destroy(atlas);
            if(rotors)UnityEngine.Object.Destroy(rotors);
            atlas=rotors=null;
        }
    }
}
