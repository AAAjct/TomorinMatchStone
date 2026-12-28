using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed class QuarryMenu : MonoBehaviour
    {
        public Texture2D valley, minato, items;
        public Font typeface;
        QuarryUI ui;
        RectTransform hero;

        void Awake()
        {
            Application.targetFrameRate=60;
            ui=new QuarryUI(typeface,items);
            new GameObject("Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var canvas=new GameObject("Main Menu",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,800);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var bg=ui.Art(canvas.transform,valley,0,0,0,0).rectTransform;
            bg.anchorMin=Vector2.zero;
            bg.anchorMax=Vector2.one;
            var shade=ui.Box(bg,0,0,0,0,Hex("10253035")).rectTransform;
            shade.anchorMin=Vector2.zero;
            shade.anchorMax=Vector2.one;
            var stage=Area(bg,"青石山谷",0,0,1280,800);
            stage.anchorMin=stage.anchorMax=stage.pivot=Vector2.one*.5f;
            hero=Area(stage,"凑企鹅",688,212,400,496);
            ui.Box(hero,24,448,380,54,Hex("17242A70"),"Shadow");
            ui.Art(hero,minato,0,0,400,496);
            ui.Icon(hero,0,269,45,249,true);
            ui.Icon(stage,4,958,539,178);
            var card=ui.Box(stage,102,136,490,528,Panel,"Frame").rectTransform;
            ui.Box(card,108,60,104,3,Steel);
            ui.Box(card,229,46,32,32,Gold,"Star");
            ui.Box(card,278,60,104,3,Steel);
            ui.Label(card,"企鹅寻石",0,82,490,110,78,Gold);
            var run=JsonUtility.FromJson<QuarryRun>(PlayerPrefs.GetString(QuarryGame.SaveKey,"{}"));
            bool resume=run.strikes>0 || run.total>0 || run.cleared>0;
            string info=resume?"已突破 "+run.cleared+" 层    ·    累计 "+QuarryRun.Number(run.total)+" 块石头":"和凑企鹅一起寻找星海之心";
            ui.Label(card,info,0,198,490,48,22,Pale);
            var start=ui.Box(card,58,282,374,84,Gold,"Frame");
            Bind(start,()=>SceneManager.LoadScene("TomorinWork"));
            ui.Label(start.transform,resume?"继续游戏":"开始游戏",0,0,374,80,32,Brown);
            var quit=ui.Box(card,58,388,374,72,Blue,"Frame");
            Bind(quit,Quit);
            ui.Label(quit.transform,"退出游戏",0,0,374,68,25,White);
        }

        void Update() => hero.anchoredPosition=new Vector2(688,-212+5*Mathf.Sin(Time.unscaledTime*2));
        void OnDestroy() => ui?.Dispose();

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }
}
