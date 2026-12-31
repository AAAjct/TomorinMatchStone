using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {

        static readonly string[] SkinNames={"吉他","底图","石头","凑企鹅"};
        static readonly int[] SkinDisplayOrder={3,0,2,1}; // Keep saved slot IDs stable.
        readonly Texture2D[] skins=new Texture2D[SkinNames.Length];
        RectTransform skinDialog;
        Text skinHint;
        static string SkinPath(int i) => Path.Combine(Application.persistentDataPath,"QuarrySkin"+i+".img");

        void Skins(bool tap=true)
        {
            float offset=tap ? 0 : ListOffset();
            var p=Open("自定义",756,692,tap);
            skinDialog=dialog;
            skinHint=ui.Label(p,"PNG / JPG / JPEG   ·   最大 8 MB，长宽不超过 4096",10,76,736,42,20,Pale);
            var list=PanelList(p,"Skins",24,126,708,537,SkinDisplayOrder.Length*137-11,offset);
            for(int i=0;i<SkinDisplayOrder.Length;i++)
            {
                int slot=SkinDisplayOrder[i];
                var row=ui.Box(list,0,i*137,708,126,Ink,"Frame").rectTransform;
                var image=skins[slot];
                if(!image && slot==0)
                {
                    var g=Area(row,"Guitar",24,63,154,68);
                    g.pivot=new Vector2(0,.5f);
                    g.gameObject.AddComponent<QuarryGuitar>().raycastTarget=false;
                }
                else
                {
                    var t=image?image:slot==1?valley:slot==2?ore:minato;
                    float k=Mathf.Min(166f/t.width,104f/t.height);
                    ui.Art(row,t,102-t.width*k/2,63-t.height*k/2,t.width*k,t.height*k);
                }
                ui.Label(row,SkinNames[slot],206,16,135,48,28,White,TextAnchor.MiddleLeft);
                ui.Label(row,image?"自定义":"默认",206,66,135,35,20,image?Green:Pale,TextAnchor.MiddleLeft);
                ActionButton(row,"导入图片",345,33,172,()=>{ sound.Toggle(); PickSkin(slot); },true);
                ActionButton(row,"恢复默认",529,33,155,()=>{ sound.Toggle(); ChangeSkin(slot,null); });
            }
        }

        bool SuppressPickerEscape()
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return music.ImagePickerBusy || Time.frameCount<=music.imagePickerClosed+1;
#else
            return false;
#endif
        }

        void PickSkin(int slot)
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var original=skinDialog;
            music.PickWindows(path=>
            {
                if(original && dialog==original && !string.IsNullOrEmpty(path)) ChangeSkin(slot,path);
            });
#elif UNITY_EDITOR
            string path=UnityEditor.EditorUtility.OpenFilePanelWithFilters("导入图片","",new[]{"图片","png,jpg,jpeg"});
            if(!string.IsNullOrEmpty(path)) ChangeSkin(slot,path);
#elif UNITY_ANDROID
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            using var picker=new AndroidJavaClass("com.quarry.music.Picker");
            picker.CallStatic("image",activity,gameObject.name,slot,Application.temporaryCachePath);
#elif UNITY_WEBGL
            QuarryPickImage(slot);
#else
            SkinError();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void QuarrySyncImages();
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void QuarryPickImage(int slot);
#endif
        [UnityEngine.Scripting.Preserve]
        public void OnQuarryImage(string value)
        {
            if(!int.TryParse(value,out int i) || i<0 || i>=skins.Length) { SkinError(); return; }
#if UNITY_WEBGL && !UNITY_EDITOR
            string path="/tmp/quarry"+i;
#else
            string path=Path.Combine(Application.temporaryCachePath,"quarry"+i);
#endif
            try { ChangeSkin(i,path); }
            finally { if(File.Exists(path)) File.Delete(path); }
        }

        void SkinError()
        {
            if(skinDialog && dialog==skinDialog) skinHint.text="图片读取失败，请选择 8 MB 以内的 PNG 或 JPG 图片";
        }

        // Check dimensions before Unity allocates the decoded texture.
        static bool ValidSize(byte[] b)
        {
            int Word(int n) => b[n]*256+b[n+1];
            bool Valid(int n) => n>0 && n<=4096;
            if(b.Length<24) return false;
            if(Word(0)==0x8950 && Word(2)==0x4e47)
                return Word(16)==0 && Word(20)==0 && Valid(Word(18)) && Valid(Word(22));
            if(Word(0)!=0xffd8) return false;
            for(int p=2;p+8<b.Length;)
            {
                if(b[p++]!=255) return false;
                while(p<b.Length && b[p]==255) p++;
                if(p+7>=b.Length) break;
                int code=b[p++], len=Word(p);
                if(len<2 || p+len>b.Length) return false;
                if(code>=0xc0 && code<=0xc3) return Valid(Word(p+3)) && Valid(Word(p+5));
                if(code==0xda) break;
                p+=len;
            }
            return false;
        }

        static Texture2D ReadSkin(string path,out byte[] data)
        {
            if(new FileInfo(path).Length>8388608) throw new InvalidDataException();
            data=File.ReadAllBytes(path);
            if(!ValidSize(data)) throw new InvalidDataException();
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp, name="自定义" };
            try
            {
                if(!t.LoadImage(data,true)) throw new InvalidDataException();
                return t;
            }
            catch { Destroy(t); throw; }
        }

        void LoadSkins()
        {
            for(int i=0;i<skins.Length;i++)
            {
                string path=SkinPath(i);
                if(!File.Exists(path)) continue;
                try { skins[i]=ReadSkin(path,out _); }
                catch(Exception e) { Debug.LogWarning(e.Message); }
            }
        }

        void ChangeSkin(int i,string path)
        {
            string dest=SkinPath(i);
            Texture2D next=null;
            try
            {
                if(path==null) File.Delete(dest);
                else
                {
                    next=ReadSkin(path,out var bytes);
                    string temp=dest+".tmp";
                    File.WriteAllBytes(temp,bytes);
                    if(File.Exists(dest)) File.Replace(temp,dest,null);
                    else File.Move(temp,dest);
                }
            }
            catch(Exception e)
            {
                if(next) Destroy(next);
                Debug.LogWarning(e.Message);
                SkinError();
                return;
            }
            if(skins[i]) Destroy(skins[i]);
            skins[i]=next;
#if UNITY_WEBGL && !UNITY_EDITOR
            QuarrySyncImages();
#endif
            ApplySkins();
            LayoutActors();
            if(skinDialog && dialog==skinDialog) Skins(false);
        }

        void ApplySkins()
        {
            penguin.custom=skins[3]!=null;
            penguin.texture=penguin.custom?skins[3]:minato;
            penguin.guitar.custom=skins[0];
            penguin.guitar.SetAllDirty();
            if(region==0) landscape.GetComponent<RawImage>().texture=skins[1]?skins[1]:valley;
            boulder.GetComponent<RawImage>().texture=skins[2]?skins[2]:ore;
        }
    }
}
