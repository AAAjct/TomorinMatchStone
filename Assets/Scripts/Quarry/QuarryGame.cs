using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using static PenguinQuarry.QuarryUI;
using static PenguinQuarry.QuarryRun;
using Random = UnityEngine.Random;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame : MonoBehaviour
    {
        public Texture2D valley, regions, ore, minato, items;
        public Font typeface;
        public Shader oreShader;

        internal const string SaveKey = "Quarry.Run.v1";
        const float Side = 530;
        static readonly string[] Gems = { "FFBA38","FF7538","37F69D","FF356C","AA63FF","32E9FF" };
        QuarryRun run;
        QuarryUI ui;
        QuarrySound sound;
        Material mineral;
        RectTransform root, field, world, landscape, shop, hero, pick, boulder, meter, topButtons, stage;
        Text layerNotice;
        float layerAt;
        Text balance, power, critical, zone, distance, message, pointCount, streak;
        Image muteLine;
        RawImage powerIcon;
        RectTransform[] motes = new RectTransform[18];
        const int ChipCount=40, LootCount=44;
        QuarryParticles chips, loot;
        readonly Vector2[] chipPositions=new Vector2[ChipCount], speeds=new Vector2[ChipCount];
        readonly float[] lives=new float[ChipCount];
        int spawnedChips;
        int chipIndex, quantity;
        float swingDuration=.24f, shopAt;
        bool shopDirty;
        int lastTempo;
        float clock, swing, lastReward, toastUntil, saveAt, hudAt;
        float width, left;
        Vector2Int lastScreen;
        Canvas canvas;

        void Awake()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            run = JsonUtility.FromJson<QuarryRun>(PlayerPrefs.GetString(SaveKey, "{}"));
            CreateView(run.Migrate());
        }

#if UNITY_EDITOR
        // A script reload keeps the run and Canvas but discards delegates and readonly UI pools.
        void OnEnable()
        {
            if (!Application.isPlaying || !canvas || run==null || ui!=null) return;
            canvas.gameObject.SetActive(false);
            Destroy(canvas.gameObject);
            if (mineral) Destroy(mineral);
            if (oreTiles) Destroy(oreTiles);
            dialog=play=null;
            skillAge=1;
            CreateView(run.Migrate());
        }
#endif

        void CreateView(bool migrated)
        {
            BuildRoute(pinned);
            ui = new QuarryUI(typeface,items);
            // Warm the changing digits before a large payout can resize the font atlas.
            foreach (int size in new[]{ 18,21,33,38,42,52,77 })
                typeface.RequestCharactersInTexture("+0123456789,.万亿",size);

            mineral = new Material(oreShader);
            if (!EventSystem.current && !FindAnyObjectByType<EventSystem>())
                new GameObject("Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
            canvas = new GameObject("企鹅寻石",typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            sound = new QuarrySound(canvas.gameObject,run.muted);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            root = (RectTransform)canvas.transform;
            field = Area(root,"Valley",0,0,920,900);
            landscape = ui.Art(field,valley,0,0,920,900).rectTransform;
            world = Area(field,"Mining",0,0,920,900);
            MakeWorld();
            MakeHud();
            MakeShop();
            MakeJackpot();
            MakeLuckHint();
            MakeToolHint();
            MakeImpact();
            MakeActionEffects();
            MakeUnlockNotice();
            // Keep the HUD and rewards above flying loot and rock fragments.
            headline.SetAsLastSibling();
            balance.transform.SetAsLastSibling();
            power.transform.parent.SetAsLastSibling();
            fire.transform.SetAsLastSibling();
            energy.transform.SetAsLastSibling();
            message.transform.SetAsLastSibling();
            Layout();
            EnterZone(run.ResumeZone);
            if (run.Seal) AdvanceLayers();
            else if (migrated) Toast("原有加点已保留");
            Refresh();
        }

        void Layout()
        {
            float scale = Mathf.Min(Screen.height / 900f, Screen.width / 1320f);
            if (scale <= 0) return;
            lastScreen = new Vector2Int(Screen.width,Screen.height);
            canvas.scaleFactor = scale;
            width = Screen.width / scale;
            float h = Screen.height / scale;
            int columns = h>width*1.35f ? 2 : h>width*.86f ? 3 : 1;
            float fieldHeight = LayoutShop(columns,h);
            float fieldScale = Mathf.Min((columns==1 ? width-Side : width)/790f,fieldHeight/900f);
            field.localScale = Vector3.one*fieldScale;
            left = (columns==1 ? width-Side : width)/fieldScale;
            if (dialog && dialog.name=="Modal")
                dialog.localScale=Vector3.one*Mathf.Min(width/960f,h/840f);
            h = fieldHeight/fieldScale;
            float center = left / 2;
            field.anchoredPosition = new Vector2(0,(900-h)*fieldScale/2);
            field.sizeDelta = new Vector2(left,900);
            // Keep the path under the actors; crop the edges instead of squeezing the skyline.
            float panorama = Mathf.Max(left,1600);
            landscape.sizeDelta = new Vector2(panorama,h);
            landscape.anchoredPosition = new Vector2((left-panorama)*.5f,(h-900)*.5f);
            world.anchoredPosition = new Vector2(center-460,0);
            // Leave room for the map button even at the peak of the balance pulse.
            balance.rectTransform.sizeDelta=new Vector2(Mathf.Min(800,(left-430)/1.11f),105);
            topButtons.anchoredPosition = new Vector2(left-150,-25);
            stage.anchoredPosition = new Vector2(center-374,-705);
        }

        void MakeWorld()
        {
            ui.Box(world,331,630,484,78,Hex("44242E83"),"Shadow");
            ui.Box(world,127,653,199,43,Hex("45233989"),"Shadow");
            var rock = ui.Art(world,ore,348,349,454,337);
            rock.material = mineral;
            boulder = rock.rectTransform;
            Pivot(boulder,.5f,.05f);
            hero = Area(world,"凑企鹅",121,376,197,312);
            Pivot(hero,.5f,0);
            ui.Art(hero,minato,-24,0,251,312);
            pick = ui.Icon(hero,0,142,33,165,true).rectTransform;
            Pivot(pick,.2f,.2f);
            for (int i=0;i<motes.Length;i++)
            {
                float s = i%3 == 0 ? 12 : 6;
                motes[i] = ui.Box(world,0,0,s,s,Hex("FFF5AADB"),"Star").rectTransform;
                Pivot(motes[i],.5f,.5f);
            }
            board = Area(world,"Expedition",338,300,480,390);
            chips=QuarryParticles.Create(world,"Chips",ChipCount);
        }

        void MakeHud()
        {
            topButtons = Area(field,"Controls",0,0,130,58);
            var audio = Button(topButtons,0,0,56,56,Blue,ToggleSound);
            ui.Box(audio.transform,13,12,30,30,White,"Sound");
            muteLine = ui.Box(audio.transform,12,12,42,5,Gold);
            muteLine.rectTransform.localRotation = Quaternion.Euler(0,0,-45);
            var settings = Button(topButtons,68,0,56,56,Blue,Settings);
            ui.Box(settings.transform,13,12,30,30,White,"Settings");
            var map = Button(field,24,25,141,56,Blue,Map);
            ui.Box(map.transform,15,11,31,31,Gold,"Map");
            ui.Label(map.transform,"地图",49,-2,80,56,25,White);
            balance = ui.Label(world,"",60,63,800,105,76,Color.white,TextAnchor.MiddleCenter,3);
            balance.resizeTextMinSize=26;
            balance.resizeTextMaxSize=76;
            balance.resizeTextForBestFit=true;
            balance.horizontalOverflow=HorizontalWrapMode.Wrap;
            balance.verticalOverflow=VerticalWrapMode.Truncate;
            var stats = ui.Box(world,247,165,426,60,Panel,"Frame").transform;
            powerIcon=ui.Icon(stats,0,15,5,46);
            power = ui.Label(stats,"",65,0,169,55,23,White,TextAnchor.MiddleLeft);
            ui.Box(stats,234,14,2,29,Steel);
            critical = ui.Label(stats,"",237,0,183,55,22,Gold);
            stage = ui.Box(field,0,0,748,171,Hex("233738F7"),"Frame").rectTransform;
            zone = ui.Label(stage,"",26,7,338,49,26,White,TextAnchor.MiddleLeft,emphasis:true);
            distance = ui.Label(stage,"",366,7,356,49,23,Gold,TextAnchor.MiddleRight);
            ui.Box(stage,24,58,700,14,Ink);
            meter = ui.Box(stage,26,60,0,10,Gold).rectTransform;
            MakeActions();
            message = ui.Label(world,"",20,242,300,55,23,Gold,TextAnchor.MiddleCenter,3);
            Pivot(message.rectTransform,.5f,.5f);
            message.enabled = false;
        }

        void Update()
        {
            if (lastScreen.x != Screen.width || lastScreen.y != Screen.height) Layout();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (dialog) Close(); else Settings();
            }
            float dt = Time.unscaledDeltaTime;
            if (dialog) miningHold=null;
            else
            {
                clock += dt;
                if (!Practice && !run.Seal && run.frenzy>0)
                {
                    run.frenzy = Mathf.Max(0,run.frenzy-dt);
                    if (run.frenzy==0) Refresh();
                }
                TickZone(dt);
                Animate(dt);
            }
            AnimateLabels();
            if (luckHint.gameObject.activeSelf) UpdateLuckHint();
            if (hoverTool>=0) UpdateToolHint();
            if (!dialog && clock>=hudAt)
            {
                if (region!=0 || run.frenzy>0 || lastTempo>0) RefreshStatus();
                hudAt=clock+.2f;
            }
            if (!dialog && shopDirty && clock>=shopAt) RefreshShop(true);
            if (Time.unscaledTime >= saveAt) Save();
        }

        void Reward(double quality,bool perfect,Vector2 at)
        {
            if (dialog || (run.Seal && !Practice)) return;
            bool manual=region==0;
            float elapsed=manual && lastTap<0 ? 1 : Mathf.Max(.01f,clock-lastReward);
            lastReward=clock;
            if (manual)
            {
                lastTempo=run.TempoBonus(elapsed);
                lastTap=clock;
            }
            trialFired=false;
            Harvest h = Practice ? default : run.Resolve(elapsed,perfect,quality,manual);
            if (Practice) ShowPractice(perfect);
            else AddMiningTotal(h);
            bool smash=manual && perfect;
            bool chain=!Practice && run.combo==5;
            bool vent=h.ignited || h.released;
            bool massive=h.ore>=2 || smash || chain || vent || h.critical || h.pierced || h.delivery>0;
            bool strong=perfect || massive;
            float duration=.31f*100/run.Speed();
            swingDuration=manual ? Mathf.Max(.075f,Mathf.Min(duration,elapsed*.88f)) : duration;
            swing=1;
            Vector2 pos=at+new Vector2(338,300);
            sound.Reward(region,strong,perfect);
            if (h.crystal) CollectCrystal(pos);
            Launch(pos,massive,perfect,h.ore,manual && elapsed<.18f);
            Burst(pos,strong);
            if (massive)
            {
                Color tint=h.ore>0?OreColors[h.ore]:vent?BranchColor[2]:chain?Gold:h.pierced?Cyan:h.delivery>0?Green:Gold;
                ring.pattern=vent?QuarryShockwave.Pattern.Vent:
                    h.pierced && !manual?QuarryShockwave.Pattern.Drill:
                    h.delivery>0?QuarryShockwave.Pattern.Gems:
                    h.critical?QuarryShockwave.Pattern.Cross:QuarryShockwave.Pattern.Burst;
                StartImpact(pos,tint,h.ore>=3 || smash || vent || chain);
            }
            if (run.Seal && !Practice)
            {
                AdvanceLayers();
                Refresh();
                return;
            }
            RefreshHit();
            // Keep impact feedback immediate. Coalesce bulk-price previews on rapid taps.
            if (!shopDirty && clock>=shopAt) shopAt=clock+.001f;
            shopDirty=true;
        }

        // Keep the board, input target, combo and in-flight effects intact.
        void AdvanceLayers()
        {
            int previous=run.Region, gained=0;
            while (run.Seal)
            {
                gained+=run.NextCrystals;
                run.BreakLayer();
            }
            meter.sizeDelta=new Vector2(0,10);
            string title=run.Region!=previous ? Regions[run.Region]+"解锁" : "突破第 "+run.cleared+" 层";
            layerNotice.text=title+"  ·  星晶 +"+gained;
            layerAt=Time.unscaledTime;
            ShowLayerNotice();
            // Keep synchronous PlayerPrefs disk I/O off the strike frame.
            saveAt=Mathf.Min(saveAt,Time.unscaledTime+1f);
            if (run.Won) Victory();
        }

        void ShowLayerNotice()
        {
            Fly(layerNotice,new Vector2(460,-48),Time.unscaledTime-layerAt,1.75f,18,.13f);
        }

        void Burst(Vector2 pos,bool large)
        {
            // Spread a multi-tile hit over the visible veins instead of recycling the entire pool.
            int count=Mathf.Min(large?12:5,24-spawnedChips);
            spawnedChips+=count;
            for (int i=0;i<count;i++)
            {
                int n=chipIndex++ % ChipCount;
                chipPositions[n]=new Vector2(pos.x,-pos.y);
                speeds[n]=new Vector2(Random.Range(-300,300),Random.Range(100,470));
                lives[n]=Random.Range(.3f,.6f);
            }
        }

        void Animate(float dt)
        {
            AnimateAction(dt);
            float stop=AnimateImpact(dt);
            AnimateJackpot(dt);
            // Contact is immediate. Only the recovery is timed; a new press cuts it short.
            float recovery=1-swing;
            float impact=1-Mathf.SmoothStep(0,1,recovery/.72f);
            float rebound=Mathf.Sin(Mathf.PI*Mathf.Clamp01((recovery-.48f)/.52f));
            swing = Mathf.Max(0,swing-dt/swingDuration);
            float breath = Mathf.Sin(clock*3);
            hero.localScale = new Vector3(1,1+.009f*breath,1);
            pick.localRotation = Quaternion.Euler(0,0,9+breath*3-42*impact-3*stop+4*rebound);
            for (int i=0;region!=0 && i<motes.Length;i++)
            {
                float t = clock*.24f+i*4.73f;
                motes[i].anchoredPosition = new Vector2(30 + i*49 + Mathf.Sin(t)*35,-650+Mathf.Repeat(t*80,354));
                motes[i].localScale = Vector3.one*(.6f+.6f*Mathf.Sin(t*5));
            }
            spawnedChips=0;
            chips.Clear();
            for (int i=0;i<ChipCount;i++)
            {
                if (lives[i]<=0) continue;
                lives[i]-=dt;
                if (lives[i]<=0) continue;
                speeds[i].y-=dt*1300;
                chipPositions[i]+=speeds[i]*dt;
                chips.Add(chipPositions[i],31*lives[i],lives[i]*5.59f,i%3==0?Pale:i%2==0?Gold:Steel);
            }
            float fraction = run.Won ? 1 : (float)((run.total-run.Previous)/(run.Next-run.Previous));
            float fill = Mathf.Lerp(meter.sizeDelta.x,696*Mathf.Clamp01(fraction),1-Mathf.Exp(-dt*14));
            if (Mathf.Abs(fill-meter.sizeDelta.x)>.01f)
                meter.sizeDelta = new Vector2(fill,10);
        }

        void Refresh()
        {
            muteLine.enabled = run.muted;
            Fit(power,"每镐 " + Number(run.Stat(0)),21,13);
            zone.text = Regions[region] + "    " + (Practice ? "试玩" : run.Won ? "自由采石" : "第 " + (run.cleared+1) + " / 36 层");
            energy.enabled=region!=0;
            if (region!=0) powerIcon.canvasRenderer.SetColor(Color.white);
            mineral.SetFloat("_Amount",region == 0 ? 0 : 1);
            mineral.SetColor("_Gem",Hex(Gems[region]));
            RefreshHit();
            RefreshShop();
        }

        void RefreshHit()
        {
            balance.text = Number(run.stones) + " <size=36>石头</size>";
            critical.text = "重击 " + run.strikes%run.Interval + "/" + run.Interval + "   ×" + run.Critical;
            Fit(distance,Practice ? Modes[region] : "累计 " + Number(run.total) + (run.Won ? "" : " / " + Number(run.Next)),23,17);
            RefreshActions();
            RefreshStatus();
            hudAt=clock+.2f;
        }

        void RefreshStatus()
        {
            if (clock-lastTap>=.55f) lastTempo=0;
            string tempo = region==0 ? (lastTempo>0 ? "    连点 +"+lastTempo+"%" : "") :
                "    蓄力 " + Mathf.Clamp((int)((clock-lastReward)*100/(12+2*run.ranks[5])),0,100)+"%";
            string heat = run.frenzy>0 ? "狂热 ×"+run.Rage+"    还剩 "+Mathf.CeilToInt(run.frenzy)+" 秒" :
                "狂热 " + Mathf.Min(100,(int)(100*run.heat/run.HeatGoal)) + "%";
            if (run.resonance>0) heat+="    共振 "+run.resonance+" 次";
            Fit(streak,Practice ? "试玩不计入进度" : "镐速 "+run.Speed()+"%"+tempo+"\n"+heat,22,16);
        }

        static void Fit(Text label,string value,int size,int min)
        {
            if (label.text==value) return;
            label.text=value;
            label.fontSize=size;
            float width=label.preferredWidth;
            float available=label.rectTransform.rect.width;
            if (width>available)
            {
                label.fontSize=Mathf.Max(min,Mathf.FloorToInt(size*available/width));
                if (label.fontSize>min && label.preferredWidth>available) label.fontSize--;
            }
        }

        const float ToastLife=1.8f;

        void Toast(string s)
        {
            message.text=s;
            message.fontSize=23;
            FitLabel(message,290);
            toastUntil=Time.unscaledTime+ToastLife;
            ShowToast();
        }

        // Feedback expires even while a dialog freezes the mining clock.
        void AnimateLabels()
        {
            if (unlockNotice.gameObject.activeSelf) AnimateUnlockNotice();
            if (message.enabled) ShowToast();
            if (layerNotice.enabled) ShowLayerNotice();
            if (crystalBonus.enabled) AnimateCrystal();
            if (headline.gameObject.activeSelf) ShowHeadline();
        }

        void ShowToast() => Fly(message,new Vector2(173,-278),
            Time.unscaledTime-toastUntil+ToastLife,ToastLife,21,.12f);

        static void FitLabel(Text label,float width)
        {
            float desired=label.preferredWidth;
            if (desired>width) label.fontSize=Mathf.FloorToInt(label.fontSize*width/desired);
        }

        static void Fly(Text label,Vector2 origin,float elapsed,float life,float lift,float punch)
        {
            label.enabled=elapsed<life;
            if (label.enabled)
                label.canvasRenderer.SetAlpha(PopPose(label.rectTransform,origin,elapsed,life,lift,punch));
        }

        static float PopPose(RectTransform rt,Vector2 origin,float elapsed,float life,float lift,float punch)
        {
            float t=Mathf.Clamp01(elapsed/life);
            // Fast stretch, short squash, then a smaller rebound. Transform only, no font rebuild.
            float hit=Mathf.SmoothStep(0,1,elapsed/.045f);
            float recoil=Mathf.SmoothStep(0,1,(elapsed-.045f)/.075f);
            float rebound=Mathf.SmoothStep(0,1,(elapsed-.12f)/.075f);
            float settle=Mathf.SmoothStep(0,1,(elapsed-.195f)/.10f);
            float fade=Mathf.SmoothStep(0,1,(t-.64f)/.36f);
            float kick=hit-recoil;
            float scale=1+punch*(kick-.24f*(recoil-rebound)+.14f*(rebound-settle))-.16f*fade;
            float stretch=punch*(.4f*kick-.26f*(recoil-rebound)-.6f*(1-hit));
            rt.localScale=new Vector3(scale-.4f*stretch,scale+stretch,1);
            rt.anchoredPosition=origin+Vector2.up*(lift*(.29f*hit+.52f*t+.19f*fade+.09f*kick));
            return 1-fade;
        }

        void Save()
        {
            if (run == null) return;
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(run));
            PlayerPrefs.Save();
            saveAt = Time.unscaledTime + 12;
        }
        readonly Vector2[] startAt=new Vector2[LootCount], bends=new Vector2[LootCount];
        readonly int[] lootOre=new int[LootCount];
        readonly float[] arrival=new float[LootCount];
        int lootId;
        float pulse;
        Image fire, energy;
        void MakeJackpot()
        {
            Pivot(balance.rectTransform,.5f,.5f);
            fire=ui.Box(world,255,214,0,5,Gold);
            energy=ui.Box(world,255,213,0,5,Cyan);
            MakeOreEffects();
        }

        void Launch(Vector2 pos,bool massive,bool perfect,int tier=0,bool rapid=false)
        {
            if (tier>=2) StartOreBurst(pos,tier);
            // Keep enough slots for the complete flight even at twelve strikes a second.
            int count=rapid ? (massive?5:3) : massive?10:perfect?7:4;
            for (int i=0;i<count;i++)
            {
                int n=lootId;
                lootId=(lootId+1)%LootCount;
                Vector2 start=new Vector2(pos.x,-pos.y);
                arrival[n]=clock+.58f+i*.009f;
                startAt[n]=start;
                // Fan out to the left of the fixed running total, then curl into the balance.
                bends[n]=region==0
                    ? new Vector2(Random.Range(38,216),Random.Range(-490,-332))
                    : start+new Vector2(Random.Range(-260,230),Random.Range(85,365));
                lootOre[n]=tier;
            }
        }

        void AnimateJackpot(float dt)
        {
            AnimateFlights();
            pulse=Mathf.Max(0,pulse-dt*1.3f);
            loot.Clear();
            DrawOreBurst();
            for(int i=0;i<LootCount;i++)
            {
                if (arrival[i]<=0) continue;
                float t=1-(arrival[i]-clock)/.58f;
                if (t<0) continue;
                if (t>=1) { arrival[i]=0; pulse=.11f; continue; }
                var p=startAt[i]*((1-t)*(1-t))+bends[i]*(2*t*(1-t))+new Vector2(460,-118)*(t*t);
                int tier=lootOre[i];
                float size=((region==0?32:38)+tier*4)*(.25f+.85f*Mathf.Sin(t*Mathf.PI));
                if (tier>0) loot.Add(p,size*1.65f,0,OreGlow[tier],LightUV);
                loot.Add(p,size,t*4.54f,Color.white,OreTile(tier));
            }
            balance.rectTransform.localScale=Vector3.one*(1+pulse*.65f);
            bool hot=run.frenzy>0 && !Practice;
            float level=hot?run.frenzy/run.Duration:run.heat/run.HeatGoal;
            fire.rectTransform.sizeDelta=new Vector2(Practice ? 0 : Mathf.Round(410*Mathf.Clamp01(level)),5);
            fire.color=hot?Hex("FF793F"):Gold;
            if (region==0)
            {
                powerIcon.canvasRenderer.SetColor(Color.Lerp(Steel,Color.white,run.TapReady(clock)));
                return;
            }
            float charge=Mathf.Clamp01((clock-lastReward)/(12+2*run.ranks[5]));
            energy.rectTransform.sizeDelta=new Vector2(Practice || run.Seal?0:Mathf.Round(410*charge),3);
        }

        void OnApplicationFocus(bool focus) { if (!focus) { miningHold=null; Save(); } }
        void OnApplicationPause(bool paused) { if (paused) { miningHold=null; Save(); } }
        void OnDestroy()
        {
            Save();
            ui?.Dispose();
            sound?.Dispose();
            if (oreTiles) Destroy(oreTiles);
            if (mineral) Destroy(mineral);
        }
    }
}