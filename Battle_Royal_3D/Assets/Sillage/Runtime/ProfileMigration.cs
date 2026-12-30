using System;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Sillage
{
    internal static class ProfileMigration
    {
        const string Flag="stormdive.profile.v2";

        // Le second processus de vérification démarre sans préférences, sans effacer
        // celles de l'utilisateur et sans les écrire depuis deux processus simultanés.
        static readonly bool Fresh = Array.IndexOf(Environment.GetCommandLineArgs(),"-sd-fresh")>=0;
        internal static int Int(string key,int fallback)=>Fresh?fallback:PlayerPrefs.GetInt(key,fallback);
        internal static float Number(string key,float fallback)=>Fresh?fallback:PlayerPrefs.GetFloat(key,fallback);

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]
        static extern int RegOpenKeyExW(IntPtr root,string path,uint options,uint access,out IntPtr key);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]
        static extern int RegQueryValueExW(IntPtr key,string name,IntPtr reserved,out uint kind,[Out] byte[] bytes,ref uint length);
        [DllImport("advapi32.dll")]
        static extern int RegCloseKey(IntPtr key);
#endif
        public static void Import()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Fresh || PlayerPrefs.HasKey(Flag)) return;
            IntPtr legacy=IntPtr.Zero;
            try {
                var currentUser=new IntPtr(unchecked((int)0x80000001));
                int status=RegOpenKeyExW(currentUser,@"Software\DefaultCompany\Sillage",0,1,out legacy);
                if(status!=0 && status!=2){Debug.LogWarning("Profil précédent inaccessible ("+status+")");return;}
                int copied=0;
                void Copy(string name,uint suffix,bool number=false)
                {
                    if(PlayerPrefs.HasKey(name))return;
                    byte[] data=new byte[8];
                    uint length=8;
                    if(RegQueryValueExW(legacy,name+"_h"+suffix,IntPtr.Zero,out uint kind,data,ref length)!=0)return;
                    if(number) {
                        float value=length==8?(float)BitConverter.ToDouble(data,0):
                            length==4?BitConverter.ToSingle(data,0):float.NaN;
                        if(!(value>=0 && value<=1))return;
                        PlayerPrefs.SetFloat(name,value);
                    } else {
                        if(length!=4 || kind!=4)return;
                        PlayerPrefs.SetInt(name,BitConverter.ToInt32(data,0));
                    }
                    copied++;
                }
                if(status==0) {
                    // Noms complets lus dans le profil Windows de la version 1.
                    Copy("sillage.sens",1559212505,true);
                    Copy("sillage.sound",4209601521,true);
                    Copy("sillage.layout",2824722600);
                    Copy("sillage.graphics",1382422151);
                    Copy("sillage.skin",1559214445);
                    Copy("sillage.glider",2251309955);
                    Copy("sillage.emote",4240051684);
                }
                PlayerPrefs.SetInt(Flag,1);PlayerPrefs.Save();
                Debug.Log($"Profil STORMDIVE · {copied} paramètres importés");
            } catch(Exception e) {Debug.LogWarning("Import du profil indisponible · "+e.Message);}
            finally { if(legacy!=IntPtr.Zero)RegCloseKey(legacy); }
#endif
        }
    }
}
