using System.Collections.Generic;
using Esper.ESave.SavableObjects;
using Newtonsoft.Json.Linq;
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
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class QuarrySave
    {
        static readonly Dictionary<string,string> Labels = new Dictionary<string,string>
        {
            [QuarryGame.SaveKey]="游戏进度", [QuarryMusic.Key]="音乐盒",
            ["members"]="成员等级", ["band"]="当前乐队", ["autoRecruit"]="自动招募",
            ["fraction"]="收益余数", ["balanceCarry"]="余额余数", ["totalCarry"]="累计余数",
            ["plants"]="旧设施等级", ["research"]="旧研究值", ["legacyRate"]="继承产速",
            [nameof(QuarryRun.Crystals)]="剩余灵感菇",
            ["crystalSpent"]="招募消耗灵感菇", ["inheritedRanks"]="转生继承天赋等级", ["stones"]="石头数量",
            ["total"]="累计石头", ["strikes"]="配石次数", ["achievements"]="成就标记",
            ["challenges"]="挑战标记", ["claimed"]="已领取标记", ["previousStrikes"]="历史配石次数",
            ["bestLayer"]="最高层数", ["minedCrystals"]="配石掉落灵感菇", ["dryHits"]="灵感菇保底进度",
            ["cleared"]="已通过层数", ["spots"]="矿点标记", ["combo"]="连击数",
            ["frenzy"]="狂热剩余时间", ["levels"]="工具等级", ["ranks"]="天赋等级",
            ["heat"]="狂热进度", ["crates"]="满载进度", ["depth"]="穿透进度",
            ["resonance"]="共振", ["cargo"]="货物", ["reserve"]="储备",
            ["spent"]="工具已用次数", ["fired"]="触发标记", ["echo"]="回响",
            ["pursuit"]="追击", ["ironStreak"]="连续铁矿次数", ["oreEcho"]="矿石回响",
            ["muted"]="静音", ["autoMine"]="自动挖矿", ["assistRemainder"]="助力余数",
            ["autoTalent"]="自动加点", ["treeSelection"]="选中天赋",
            ["treeZoom"]="天赋树缩放", ["treeFocusX"]="天赋树焦点横坐标", ["treeFocusY"]="天赋树焦点纵坐标",
            ["selectedZone"]="选中区域", ["pacingStart"]="节奏起点", ["economyVersion"]="经济版本",
            ["progressOffset"]="进度偏移", ["globalRanks"]="全局升级等级", ["rebirths"]="转生次数",
            ["souls"]="冰冰冰", ["ascensions"]="升华次数", ["prestige"]="声望",
            ["baseSoulsEarned"]="累计基础冰冰冰", ["stardust"]="旧星尘", ["depthPercent"]="深挖加成百分比",
            ["savedUtcTicks"]="存档时间UTC刻度", ["idleRemainder"]="挂机收益余数", ["autoUpgrade"]="自动升级",
            ["tracks"]="歌曲列表", ["current"]="当前歌曲", ["mode"]="播放模式",
            ["volume"]="音乐音量", ["restoreVolume"]="静音前音量", ["musicMuted"]="音乐静音", ["effects"]="音效音量", ["effectsMuted"]="音效静音", ["restoreEffects"]="静音前音效音量", ["order"]="播放顺序",
            ["paused"]="已暂停", ["position"]="播放进度秒", ["duration"]="歌曲时长秒",
            ["id"]="歌曲编号", ["title"]="歌曲名称",
        };
        static readonly Dictionary<string,string> Keys = System.Linq.Enumerable.ToDictionary(Labels, p=>p.Value, p=>p.Key);

        static QuarrySave()
        {
            Keys["配矿次数"]="strikes";
            Keys["历史配矿次数"]="previousStrikes";
            Keys["配矿掉落灵感菇"]="minedCrystals";
            Keys["已用水晶"]="crystalSpent";
            Keys["已挖水晶"]="minedCrystals";
            Keys["未出水晶次数"]="dryHits";
            Keys["继承等级"]="inheritedRanks";
            Keys["热量"]="heat";
            Keys["矿箱数"]="crates";
            Keys["深度"]="depth";
            Keys["深度百分比"]="depthPercent";
            Keys["已用次数"]="spent";
            Keys["保存时间刻度UTC"]="savedUtcTicks";
        }

        static JObject Parse(string json)
        {
            using var text = new System.IO.StringReader(json);
            using var reader = new Newtonsoft.Json.JsonTextReader(text) { DateParseHandling = Newtonsoft.Json.DateParseHandling.None };
            var obj = JObject.Load(reader, new Newtonsoft.Json.Linq.JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            if (reader.Read()) throw new System.IO.InvalidDataException("存档末尾有多余内容");
            return obj;
        }

        // The number is the stable save ID; display names may change between releases.
        static string EntryName(string field,int i)
        {
            switch(field)
            {
                case "ranks": return i<Caps.Length ? QuarryGame.Caption(i) : "天赋";
                case "members": return i<Members.Length ? Members[i].name : "成员";
                case "levels": case "spent": return i<Tools.Length ? Tools[i] : "工具";
                case "globalRanks": return i<GlobalTalents.Length ? GlobalTalents[i] : "全局升级";
                default: return null;
            }
        }

        static JToken NamedLevels(string field,JToken value)
        {
            if(value is JArray array)
            {
                var named=new JObject();
                for(int i=0;i<array.Count;i++) named.Add($"{i+1:D2} · {EntryName(field,i)}",array[i]);
                return named;
            }
            var levels=new JArray();
            foreach(var pair in ((JObject)value).Properties())
            {
                if(!int.TryParse(pair.Name.Split(' ')[0],out int id) || id<1 || id>4096)
                    throw new System.IO.InvalidDataException("无效的等级编号："+pair.Name);
                while(levels.Count<id) levels.Add(0);
                levels[id-1]=pair.Value;
            }
            return levels;
        }

        static JObject Translate(JObject input, Dictionary<string,string> names)
        {
            var result = new JObject();
            foreach (var p in input.Properties())
            {
                if (names==Keys && p.Name=="剩余灵感菇（只读）") continue;
                string key = names.TryGetValue(p.Name, out var label) ? label : p.Name;
                string field = names==Labels ? p.Name : key;
                if (EntryName(field,0)!=null && (names==Labels ? p.Value is JArray : p.Value is JObject))
                    result.Add(key,NamedLevels(field,p.Value));
                else if (p.Value is JArray list && (key=="tracks" || key=="歌曲列表"))
                {
                    var songs = new JArray();
                    foreach (JObject song in list) songs.Add(Translate(song, names));
                    result.Add(key, songs);
                }
                else result.Add(key, p.Value);
            }
            return result;
        }

        static string Encode(Dictionary<string,SavableObject> data)
        {
            using var text = new System.IO.StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            using var writer = new Newtonsoft.Json.JsonTextWriter(text) { Formatting=Newtonsoft.Json.Formatting.Indented };
            writer.WriteStartObject();
            foreach (var pair in data)
            {
                writer.WritePropertyName(Labels[pair.Key]);
                string json=pair.Value.GetValue<string>();
                if(pair.Key!=QuarryMusic.Key)
                {
                    Translate(Parse(json), Labels).WriteTo(writer);
                    continue;
                }
                // Large playlists need only key translation, not a second tree of song objects.
                using var input=new System.IO.StringReader(json);
                using var reader=new Newtonsoft.Json.JsonTextReader(input) { DateParseHandling=Newtonsoft.Json.DateParseHandling.None };
                while(reader.Read())
                {
                    if(reader.TokenType==Newtonsoft.Json.JsonToken.PropertyName)
                    {
                        string name=(string)reader.Value;
                        writer.WritePropertyName(Labels.TryGetValue(name,out var label)?label:name);
                    }
                    else writer.WriteToken(reader,false);
                }
            }
            writer.WriteEndObject();
            writer.Flush();
            return text.ToString();
        }

        static Dictionary<string,SavableObject> Decode(string json)
        {
            var root = Parse(json);
            var result = new Dictionary<string,SavableObject>();
            foreach (string key in new[]{QuarryGame.SaveKey, QuarryMusic.Key})
            {
                // The old ESave envelope contains a JSON string under "value".
                string value = root[Labels[key]] is JObject section
                    ? Translate(section, Keys).ToString(Newtonsoft.Json.Formatting.None)
                    : (string)root[key]?["value"];
                if (value != null) result.Add(key, new SavableData<string>(key, value));
            }
            if (root.HasValues && result.Count == 0 && root["$type"] == null)
                throw new System.IO.InvalidDataException("存档缺少游戏进度或音乐盒");
            return result;
        }

        static Esper.ESave.SaveFile file;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => file = null;

        static Esper.ESave.SaveFile Open()
        {
            if (file != null) return file;
            var imported = ImportLegacy(Application.persistentDataPath);
            var save = new Esper.ESave.SaveFile(new Esper.ESave.SaveFileSetupData
            {
                fileName = "save",
                filePath = "",
                saveLocation = Esper.ESave.SaveFileSetupData.SaveLocation.PersistentDataPath,
                fileType = Esper.ESave.SaveFileSetupData.FileType.Json,
                addToStorage = false,
                encodeJson = Encode,
                decodeJson = Decode,
                backgroundTask = false
            });
            Check(save.operation, save.fullPath);
            FinishMigration(save, imported);
            return file = save;
        }

        // ESave creates an empty file on open. Finish migration before constructing it.
        static Dictionary<string,SavableObject> ImportLegacy(string directory)
        {
            string target = System.IO.Path.Combine(directory, "save.json");
            if (System.IO.File.Exists(target)) return null;

            string legacy = System.IO.Path.Combine(directory, "Saves", "Quarry.json");
            if (Application.isEditor && !System.IO.File.Exists(legacy))
                legacy = System.IO.Path.Combine(directory, "Saves", "QuarryEditor.json");

            var data = System.IO.File.Exists(legacy)
                ? Decode(System.IO.File.ReadAllText(legacy))
                : new Dictionary<string,SavableObject>();
            if (!System.IO.File.Exists(legacy + ".migrated"))
            {
                foreach (string key in new[]{QuarryGame.SaveKey, QuarryMusic.Key})
                {
                    if (data.ContainsKey(key)) continue;
                    string value = PlayerPrefs.GetString(key, "");
                    if (!string.IsNullOrEmpty(value)) data.Add(key, new SavableData<string>(key, value));
                }
            }
            if (data.Count == 0) return null;

            System.IO.Directory.CreateDirectory(directory);
            string temp = target + ".tmp";
            try
            {
                System.IO.File.WriteAllText(temp, Encode(data));
                var check = Decode(System.IO.File.ReadAllText(temp));
                foreach (var pair in data)
                    if (!check.TryGetValue(pair.Key, out var value) ||
                        !JToken.DeepEquals(Parse(value.GetValue<string>()), Parse(pair.Value.GetValue<string>())))
                        throw new System.IO.IOException("存档迁移校验失败：" + target);
                System.IO.File.Move(temp, target);
                return data;
            }
            finally
            {
                System.IO.File.Delete(temp);
            }
        }

        static void FinishMigration(Esper.ESave.SaveFile save, Dictionary<string,SavableObject> imported)
        {
            // Verify the final file through ESave, not just the temporary JSON.
            if (imported != null)
            {
                foreach (var pair in imported)
                    if (!save.HasData(pair.Key) ||
                        !JToken.DeepEquals(Parse(pair.Value.GetValue<string>()), Parse(save.GetData<string>(pair.Key, ""))))
                        throw new System.IO.IOException("存档迁移校验失败：" + save.fullPath);
            }

            string folder = System.IO.Path.Combine(save.directory, "Saves");
            string legacy = System.IO.Path.Combine(folder, "Quarry.json");
            string editor = System.IO.Path.Combine(folder, "QuarryEditor.json");
            bool hasRun = PlayerPrefs.HasKey(QuarryGame.SaveKey);
            bool hasMusic = PlayerPrefs.HasKey(QuarryMusic.Key);
            if (!hasRun && !hasMusic && !System.IO.File.Exists(legacy) &&
                !(Application.isEditor && System.IO.File.Exists(editor))) return;

            // An already existing save may have been edited. Never overwrite it or
            // discard its predecessors if a section or field is missing.
            if (imported == null)
            {
                if (!save.HasData(QuarryGame.SaveKey) || !save.HasData(QuarryMusic.Key)) return;
                var run = Parse(save.GetData<string>(QuarryGame.SaveKey, ""));
                var music = Parse(save.GetData<string>(QuarryMusic.Key, ""));
                foreach (var field in Parse(JsonUtility.ToJson(new QuarryRun())).Properties())
                    if (run[field.Name] == null) return;
                foreach (var field in Parse(JsonUtility.ToJson(new QuarryMusic())).Properties())
                    if (music[field.Name] == null) return;
            }

            if (hasRun && save.HasData(QuarryGame.SaveKey)) PlayerPrefs.DeleteKey(QuarryGame.SaveKey);
            if (hasMusic && save.HasData(QuarryMusic.Key)) PlayerPrefs.DeleteKey(QuarryMusic.Key);
            if (hasRun || hasMusic) PlayerPrefs.Save();
            if (!System.IO.Directory.Exists(folder)) return;
            RemoveLegacyFile(legacy);
            if (Application.isEditor) RemoveLegacyFile(editor);
            if (System.IO.Directory.Exists(folder) && System.IO.Directory.GetFileSystemEntries(folder).Length == 0)
                System.IO.Directory.Delete(folder);
        }

        static void RemoveLegacyFile(string path)
        {
            System.IO.File.Delete(path);
            System.IO.File.Delete(path + ".bak");
            System.IO.File.Delete(path + ".migrated");
        }

        static void Check(Esper.ESave.Threading.SaveFileOperation op, string path)
        {
            if (op?.state != Esper.ESave.Threading.SaveFileOperation.OperationState.Completed)
                throw new System.IO.IOException("ESave failed: " + path);
        }

        public static QuarryRun ReadRun(out bool migrated)
        {
            string json=Read(QuarryGame.SaveKey);
            var run=JsonUtility.FromJson<QuarryRun>(json);
            migrated=run.Migrate(Parse(json)[nameof(QuarryRun.Crystals)]==null);
            return run;
        }

        public static string Read(string key)
        {
#if UNITY_EDITOR
            // Scene previews must not create a save or consume legacy player data.
            if (!Application.isPlaying)
            {
                string path = System.IO.Path.Combine(Application.persistentDataPath, "save.json");
                if (!System.IO.File.Exists(path)) return "{}";
                var preview = Decode(System.IO.File.ReadAllText(path));
                return preview.TryGetValue(key, out var item) ? item.GetValue<string>() : "{}";
            }
#endif
            var save = Open();
            return save.HasData(key) ? save.GetData<string>(key, "{}") : "{}";
        }

        public static void Write(string key, string json, bool flush = true)
        {
            var save = Open();
            save.AddOrUpdateData(key, json);
            if (flush) Check(save.Save(), save.fullPath);
        }
    }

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
        RectTransform balanceRow, root, field, world, landscape, shop, hero, boulder, stage;
        Text layerNotice;
        float layerAt;
        Text balance, balanceUnit, zone, distance, message, pointCount;
        RectTransform[] motes = new RectTransform[18];
        const int ChipCount=40, LootCount=96;
        QuarryParticles chips, loot;
        readonly Vector2[] chipPositions=new Vector2[ChipCount], speeds=new Vector2[ChipCount];
        readonly float[] lives=new float[ChipCount];
        int spawnedChips;
        int chipIndex, quantity;
        QuarryPenguin penguin;
        float nextAuto;
        bool ramQueued;
        readonly System.Random sprayRandom=new System.Random();
        RectTransform actors;
        QuarrySpray spray;
        bool sprayPending;
        float shopAt;
        bool shopDirty;
        float clock, swing, lastReward, toastUntil, saveAt;
        float width, left;
        Vector2Int lastScreen;
        Rect safe;
        RectTransform screen;
        Image rebirthDot;
        [SerializeField] Canvas canvas;

        void Awake()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            Application.runInBackground=true;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Only the focused canvas should consume the host page's keyboard input.
            WebGLInput.captureAllKeyboardInput=false;
            gameObject.name="QuarryWeb";
#endif
            run=QuarrySave.ReadRun(out bool migrated);
            double offline=run.SettleIdle(System.DateTime.UtcNow.Ticks,true);
            CreateView(migrated);
            if(offline>0) ShowIncome("离线",offline);
            Save();
        }

#if UNITY_EDITOR
        // A script reload keeps the run and Canvas but discards delegates and readonly UI pools.
        void OnEnable()
        {
            if (!Application.isPlaying || !canvas || run==null || ui!=null) return;
            if(screen) { screen.gameObject.SetActive(false); Destroy(screen.gameObject); }
            if (mineral) Destroy(mineral);
            dialog=play=null;
            skillAge=1;
            CreateView(run.Migrate());
        }
#endif

        void CreateView(bool migrated)
        {
            if (!EventSystem.current && !FindAnyObjectByType<EventSystem>())
                new GameObject("04  输入事件",typeof(EventSystem),typeof(InputSystemUIInputModule));
            if(!canvas) canvas = new GameObject("02  主界面",typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            // Rebuilding the canvas on a script reload must not restart audio.
            if (sound==null) sound=new QuarrySound(gameObject);
            else sound.RestoreClips();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            InitMusic();
            LoadSkins();
            BuildInterface();
            MakeOreEffects();
            MakeActionEffects();
            MakeImpact();
            MakeUnlockNotice();
            headline.SetAsLastSibling();
            message.transform.SetAsLastSibling();
            Layout();
            EnterZone(run.ResumeZone);
            if (run.Seal) AdvanceLayers();
            else if (migrated) Toast("天赋树已更新，灵感菇已退回");
            UpdateGoals();
            Refresh();
        }

        void BuildInterface()
        {
            ui=new QuarryUI(typeface,items);
            foreach(int size in new[]{18,21,33,38,42,52,77})
                typeface.RequestCharactersInTexture("+0123456789,.万亿",size);
            mineral=new Material(oreShader);
            screen=Area(canvas.transform,"游戏画面",0,0,0,0);
            screen.anchorMin=Vector2.zero;
            screen.anchorMax=Vector2.one;
            var border=ui.Box(screen,0,0,0,0,Ink).rectTransform;
            border.name="安全区外背景";
            border.anchorMin=Vector2.zero;
            border.anchorMax=Vector2.one;
            root=Area(screen,"安全区",0,0,0,0);
            field = Area(root,"中央矿区",0,0,920,900);
            landscape = ui.Art(field,valley,0,0,920,900).rectTransform;
            landscape.name="矿区背景";
            world = Area(field,"采矿与特效",0,0,920,900);
            MakeWorld();
            MakeHud();
            MakeMusic();
            MakeShop();
            MakeNavigation();
        }

        void Layout() => Layout(Screen.safeArea,new Vector2Int(Screen.width,Screen.height));

        void Layout(Rect area,Vector2Int resolution)
        {
            safe=area;
            float scale = Mathf.Min(safe.height / 900f, safe.width / 1320f);
            if (scale <= 0) return;
            lastScreen = resolution;
            canvas.scaleFactor = scale;
            width = safe.width / scale;
            float h = safe.height / scale;
            root.anchoredPosition=new Vector2(safe.xMin,safe.yMax-resolution.y)/scale;
            root.sizeDelta=new Vector2(width,h);
            int columns = h>width*1.35f ? 2 : h>width*.86f ? 3 : 1;
            float navWidth=LayoutNavigation(h,columns==2);
            float fieldHeight=LayoutShop(columns,h,navWidth);
            float fieldWidth=width-navWidth-(columns==1 ? Side : 0);
            float fieldScale=Mathf.Min(fieldWidth/790f,fieldHeight/900f);
            field.localScale=Vector3.one*fieldScale;
            left=fieldWidth/fieldScale;
            if (dialog && dialog.name=="Modal")
            {
                var size=((RectTransform)dialog.GetChild(1)).sizeDelta;
                dialog.localScale=Vector3.one*Mathf.Min(width/(size.x+40),h/Mathf.Max(840,size.y+40),1.9f);
            }
            else if (dialog && tree) LayoutTree();
            h = fieldHeight/fieldScale;
            float center = left / 2;
            field.anchoredPosition = new Vector2(navWidth,(900-h)*fieldScale/2);
            field.sizeDelta = new Vector2(left,900);
            // Fit the full park image to the play area, excluding the shop.
            landscape.sizeDelta = new Vector2(left,h);
            landscape.anchoredPosition = new Vector2(0,(h-900)*.5f);
            world.anchoredPosition = new Vector2(center-460,0);
            if (loot) loot.rectTransform.anchoredPosition=world.anchoredPosition;
            LayoutActors();
            float inset=(h-900)*.5f;
            float playerWidth=left-2*PlayerMargin;
            float railScale=Mathf.Min(1.1f,playerWidth/PlayerWidth);
            transport.localScale=timeline.localScale=Vector3.one*railScale;
            transport.sizeDelta=new Vector2(playerWidth/railScale,58);
            timeline.sizeDelta=new Vector2(playerWidth/railScale,80);
            transport.anchoredPosition=new Vector2(PlayerMargin,inset-12);
            timeline.anchoredPosition=new Vector2(PlayerMargin,inset-22-58*railScale);

            float barWidth=left-36;
            float split=Mathf.Min(520,barWidth*.49f);
            stage.sizeDelta=new Vector2(left,128);
            stage.anchoredPosition=new Vector2(0,-772-inset);
            balanceRow.sizeDelta=new Vector2(split-44,88);
            balance.rectTransform.sizeDelta=new Vector2(split-136,80);
            balanceRow.anchoredPosition=new Vector2(18+split*.5f,-64);
            FitBalance();
            zone.rectTransform.anchoredPosition=new Vector2(18+split,-19);
            distance.rectTransform.anchoredPosition=new Vector2(18+split,-55);
            zone.rectTransform.sizeDelta=new Vector2(barWidth-split-20,42);
            distance.rectTransform.sizeDelta=new Vector2(barWidth-split-20,54);
        }

        void LayoutActors()
        {
            if (region!=0)
            {
                actors.localScale=Vector3.one;
                actors.anchoredPosition=Vector2.zero;
                return;
            }
            // Centre the visible swing and rock, excluding transparent sprite margins.
            float height=landscape.rect.height;
            float scale=Mathf.Min(1.55f,Mathf.Min((left-80)/660f,(height-374)/409f));
            actors.localScale=Vector3.one*scale;
            actors.anchoredPosition=new Vector2(460,-484)-new Vector2(501,-515)*scale;
            if (hitSurface)
            {
                hitSurface.localScale=actors.localScale;
                hitSurface.anchoredPosition=actors.anchoredPosition;
            }
            if(skins[1])
            {
                float ratio=left*skins[1].height/(height*skins[1].width);
                float w=Mathf.Min(1,ratio), h=Mathf.Min(1,1/ratio);
                landscape.GetComponent<RawImage>().uvRect=new Rect((1-w)/2,(1-h)/2,w,h);
                return;
            }
            // Crop vertically to keep the park ledge under the feet as the field changes shape.
            float feet=.5f+(34+167*scale)/height;
            float v=Mathf.Min(.665f/feet,.335f/(1-feet));
            float u=Mathf.Min(1,v*left*valley.height/(height*valley.width));
            landscape.GetComponent<RawImage>().uvRect=new Rect(.17f*(1-u),.335f-v*(1-feet),u,v);
        }

        Vector2 MiningPoint(Vector2 point)
        {
            var p=actors.anchoredPosition;
            return new Vector2(p.x,-p.y)+point*actors.localScale.x;
        }

        void MakeWorld()
        {
            actors=Area(world,"主角与矿石",0,0,920,900);
            var rock = ui.Art(actors,ore,357,311,454,409);
            rock.name="矿石";
            rock.material = mineral;
            boulder = rock.rectTransform;
            Pivot(boulder,.5f,.05f);
            spray=Area(actors,"矿浆",0,0,920,900).gameObject.AddComponent<QuarrySpray>();
            spray.raycastTarget=false;
            hero = Area(actors,"凑企鹅",151,346,324,340);
            Pivot(hero,.5f,.5f);
            penguin=hero.gameObject.AddComponent<QuarryPenguin>();
            penguin.texture=minato;
            penguin.raycastTarget=false;
            var guitar=Area(hero,"大吉他",0,0,160,68);
            guitar.pivot=new Vector2(0,.5f);
            guitar.localScale=Vector3.one*(324f/300);
            penguin.guitar=guitar.gameObject.AddComponent<QuarryGuitar>();
            penguin.guitar.raycastTarget=false;
            ApplySkins();
            penguin.Sample(0,run.GuitarLength);
            if(!Application.isPlaying) return;
            var sparks=Area(world,"环境星光",0,0,920,900);
            for (int i=0;i<motes.Length;i++)
            {
                float s = i%3 == 0 ? 12 : 6;
                motes[i] = ui.Box(sparks,0,0,s,s,Hex("FFF5AADB"),"Star").rectTransform;
                Pivot(motes[i],.5f,.5f);
            }
            board = Area(actors,"矿区交互",338,300,480,390);
            chips=QuarryParticles.Create(world,"碎石",ChipCount);
        }

        void MakeHud()
        {
            var map = Button(field,24,25,141,56,Blue,Map);
            ui.Box(map.transform,15,11,31,31,Gold,"Map");
            ui.Label(map.transform,"地图",49,-2,80,56,25,White);
            map.gameObject.SetActive(false);
            map.name="地图入口";
            stage=ui.Box(field,0,0,748,128,Hex("192D33FA")).rectTransform;
            stage.name="底部资源与进度";
            void Border(Vector2 min,Vector2 max,float x,float y,float w,float h)
            {
                var edge=ui.Box(stage,x,y,w,h,new Color(1f,1f,1f,.3f)).rectTransform;
                edge.anchorMin=min;
                edge.anchorMax=max;
            }
            Border(Vector2.up,Vector2.one,0,0,0,1);
            Border(Vector2.zero,Vector2.right,0,-1,0,1);
            Border(Vector2.zero,Vector2.up,0,1,1,-2);
            Border(Vector2.right,Vector2.one,-1,1,1,-2);
            balanceRow=Area(stage,"石头总数",0,0,380,92);
            Pivot(balanceRow,.5f,.5f);
            balanceRow.gameObject.AddComponent<RectMask2D>();
            balance=ui.Label(balanceRow,"",0,4,240,80,58,Gold,TextAnchor.MiddleLeft);
            balance.name="石头数量";
            balanceUnit=ui.Label(balanceRow,"石头",0,4,80,80,34,Color.white,TextAnchor.MiddleLeft);
            balanceUnit.alignByGeometry=true;
            zone=ui.Label(stage,"",0,0,338,42,26,White,TextAnchor.MiddleRight);
            zone.name="矿区与层数";
            distance=ui.Label(stage,"",0,0,356,54,22,Cyan,TextAnchor.MiddleRight);
            distance.name="产量与目标";
            balance.alignByGeometry=zone.alignByGeometry=distance.alignByGeometry=true;
            distance.horizontalOverflow=HorizontalWrapMode.Wrap;
            distance.verticalOverflow=VerticalWrapMode.Truncate;
            distance.resizeTextForBestFit=true;
            distance.resizeTextMinSize=14;
            distance.resizeTextMaxSize=22;
            message = ui.Label(world,"",20,242,300,55,23,Gold,TextAnchor.MiddleCenter);
            Pivot(message.rectTransform,.5f,.5f);
            message.name="状态提示";
            message.enabled = false;
        }

        void Update()
        {
            UpdateMusic();
            float target=navigationOpen?1f:0f;
            bool sliding=navigationProgress!=target;
            if (sliding) navigationProgress=Mathf.MoveTowards(navigationProgress,target,Time.unscaledDeltaTime/.22f);
            if (sliding || lastScreen.x != Screen.width || lastScreen.y != Screen.height || safe!=Screen.safeArea) Layout();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // A window can be minimized or restored without another focus event.
            if (lostFocus || away) UpdatePresence();
#endif
            if (away)
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                // Keep ambient motion independent of the gameplay clock and idle payout.
                AnimateAmbient(Time.unscaledTime, true);
                spray.Tick(Time.unscaledDeltaTime,region==0);
                // SettleIdle owns the payout; only replay the mining sound here.
                if (run.AutoActive && !Practice && !run.Seal && music.OutputEffects>0 &&
                    Time.unscaledTime>=nextBackgroundHit)
                {
                    nextBackgroundHit=Time.unscaledTime+(float)(1/run.TapRate());
                    if (region==3) sound.Strike(false);
                    else sound.Reward(region,false,false);
                }
#endif
                // Desktop can keep ticking; suspended phones catch up on the same checkpoint.
                if(Time.unscaledTime>=saveAt) BankBackground();
                return;
            }
            // Focus callbacks can run before the shop is rebuilt after a script reload.
            // Consume the accumulated payout only on an active gameplay frame.
            if(backgroundIncome>0)
            {
                if(run.Seal) AdvanceLayers();
                Refresh();
                if(dialog && dialog.name=="TalentTree") RefreshTree();
                else if(dialog && dialog==rebirthDialog) RebirthPanel();
                ShowIncome("后台",backgroundIncome);
                backgroundIncome=0;
            }
            if (!lostFocus && Application.isFocused && Keyboard.current?.wKey.wasPressedThisFrame==true)
                ToggleAutoMine();
            if (!lostFocus && Keyboard.current?.escapeKey.wasPressedThisFrame == true && !SuppressPickerEscape())
            {
                if (dialog) Close(); else Settings();
            }
            float dt = Time.unscaledDeltaTime;
            if (dialog || lostFocus) miningHold=null;
            clock += dt;
            if(!Practice)
            {
                RecordIncome(run.ProducePlants(dt));
                if(run.Seal) { AdvanceLayers(); Refresh(); }
            }
            if(clock>=nextIndustry)
            {
                nextIndustry=clock+.2f;
                if(!Practice && run.TryAutoUpgrade()) RefreshShop();
                bool learned=!Practice && run.TryAutoTalent();
                bool recruited=!Practice && run.TryAutoRecruit();
                if(learned || recruited)
                {
                    if(learned) Refresh();
                    else RefreshShop();
                    if(dialog && dialog.name=="TalentTree") RefreshTree(rankChanged:learned);
                    saveAt=Mathf.Min(saveAt,Time.unscaledTime+1);
                }
                if(!dialog && run.FacilityRate()>0) shopDirty=true;
                RefreshHit();
                DrawIndustry();
            }
            if (!Practice && !run.Seal && run.frenzy>0)
            {
                run.frenzy = Mathf.Max(0,run.frenzy-dt);
                if (run.frenzy==0) Refresh();
            }
            if(region!=0 && !Practice && run.AutoActive && clock>=nextAuto)
            {
                // Bonus strikes never solve or reset the puzzle under the pointer.
                nextAuto=clock+(float)(1/run.TapRate());
                Reward(1,run.combo==4,RandomRockPoint(),true);
            }
            TickZone(dt);
            Animate(dt);
            AnimateLabels();
            UpdateGoals();
            if (!dialog && shopDirty && clock>=shopAt) RefreshShop(true);
            if (Time.unscaledTime >= saveAt) Save();
        }

        void Reward(double quality,bool perfect,Vector2 at,bool bonus=false,bool assisted=false)
        {
            if (run.Seal && !Practice) return;
            bool manual=region==0;
            float elapsed=manual && lastTap<0 ? 1 : Mathf.Max(.01f,clock-lastReward);
            if(!bonus) lastReward=clock;
            if (manual) lastTap=clock;
            trialFired=false;
            Harvest h = Practice ? default : run.Resolve(elapsed,perfect,quality,manual || bonus,assisted);
            if (Practice) ShowPractice(perfect);
            else
            {
                RecordIncome(h.Total);
                AddMiningTotal(h);
            }
            bool smash=manual && perfect;
            bool chain=!Practice && run.combo==5;
            bool vent=h.ignited || h.released;
            bool massive=h.crystal || h.ore>=2 || smash || chain || vent || h.critical || h.pierced || h.delivery>0;
            bool strong=perfect || massive;
            // Resolve every hit immediately, but never interrupt a ram or build a backlog.
            if (swing>0) ramQueued=true;
            else swing=QuarryPenguin.Duration;
            // Keep the effect footprint inside the visible rock, including edge taps.
            if (manual && !autoAngle.HasValue) at=new Vector2(Mathf.Clamp(at.x,158,356),Mathf.Clamp(at.y,169,291));
            Vector2 pos=RockPoint(at);
            sound.Reward(region,strong,perfect);
            if (h.crystal) CollectCrystal(pos);
            if (h.crystal && dialog && dialog.name=="TalentTree" && !run.Seal) RefreshTree();
            Launch(pos,massive,perfect,h.ore,manual && elapsed<.18f);
            Burst(pos,strong);
            if (manual && !spray.Active && sprayRandom.Next(6)==0) sprayPending=true;
            if (manual)
            {
                StartImpact(pos,h.ore>0 ? OreColors[h.ore] : strong ? Gold : White,strong);
                if (!Practice) ParkHit(pos,h,strong);
            }
            else if (massive)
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
            int previous=run.Region, previousLayer=run.cleared;
            while (run.Seal) run.BreakLayer();
            RefreshCrystals();
            if (dialog && dialog.name=="TalentTree") RefreshTree();
            if (dialog && run.cleared!=previousLayer)
            {
                if (dialog==rebirthDialog) RebirthPanel();
                else if (dialog==confirmRebirthDialog) ConfirmRebirth();
            }
            layerNotice.text=run.Region!=previous ? Regions[run.Region]+"解锁" : "突破第 "+run.cleared+" 层";
            layerAt=Time.unscaledTime;
            ShowLayerNotice();
            // Keep synchronous ESave disk I/O off the strike frame.
            saveAt=Mathf.Min(saveAt,Time.unscaledTime+1f);
        }

        void ShowLayerNotice()
        {
            Fly(layerNotice,new Vector2(460,-695-landscape.anchoredPosition.y),Time.unscaledTime-layerAt,1.75f,18,.13f);
        }

        void Burst(Vector2 pos,bool large)
        {
            if(region==0) return;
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

        void AnimatePenguin(float dt)
        {
            if (swing>0)
            {
                swing-=dt;
                if (swing<=0 && ramQueued)
                {
                    swing+=QuarryPenguin.Duration;
                    ramQueued=false;
                }
                swing=Mathf.Max(0,swing);
            }
            else ramQueued=false;

            if (region!=0) sprayPending=false;
            if (sprayPending && swing<=QuarryPenguin.Duration-2f/30f)
            {
                spray.Fire(sprayRandom);
                sprayPending=false;
            }
            if (region==0 && run.AutoActive && autoAngle.HasValue)
            {
                // TickMining already sampled the exact contact pose before spawning effects.
                if (lastTap!=clock) SampleAutoSwing(run.TapReady(clock));
                return;
            }
            autoAngle=null;
            penguin.Sample(swing,run.GuitarLength);
        }

        void SampleAutoSwing(float phase)
        {
            float t=Mathf.SmoothStep(0,1,(phase-.12f)/.88f);
            float lift=4*t*(1-t);
            float angle=Mathf.Lerp(autoAngle.Value,StrikeAngle(autoStrikeIndex),t)+15*lift;
            // From contact to recoil and back, even when a tap is shorter than a full pose cycle.
            penguin.Sample(QuarryPenguin.Duration-(3+2*lift)/30f,run.GuitarLength,angle);
        }

        void AnimateAmbient(float time, bool breathe)
        {
            if (breathe) hero.localScale=new Vector3(1,1+.009f*Mathf.Sin(time*3),1);
            for (int i=0;region!=0 && i<motes.Length;i++)
            {
                float t = time*.24f+i*4.73f;
                motes[i].anchoredPosition = new Vector2(30 + i*49 + Mathf.Sin(t)*35,-650+Mathf.Repeat(t*80,354));
                motes[i].localScale = Vector3.one*(.6f+.6f*Mathf.Sin(t*5));
            }
        }

        void Animate(float dt)
        {
            AnimateAction(dt);
            AnimateImpact(dt);
            AnimateJackpot(dt);
            AnimatePenguin(dt);
            spray.Tick(dt,region==0);
            AnimateAmbient(Time.unscaledTime, lastTap!=clock || !autoAngle.HasValue);
            spawnedChips=0;
            chips.Clear();
            if(region==0) return;
            for (int i=0;i<ChipCount;i++)
            {
                if (lives[i]<=0) continue;
                lives[i]-=dt;
                if (lives[i]<=0) continue;
                speeds[i].y-=dt*1300;
                chipPositions[i]+=speeds[i]*dt;
                chips.Add(chipPositions[i],31*lives[i],lives[i]*5.59f,i%3==0?Pale:i%2==0?Gold:Steel);
            }
        }

        void Refresh()
        {
            Fit(zone,Regions[region]+"    第 "+(run.cleared+1)+" 层",26,18);
            mineral.SetFloat("_Amount",region == 0 ? 0 : 1);
            mineral.SetColor("_Gem",Hex(Gems[region]));
            rebirthDot.enabled=run.RebirthGain>0;
            RefreshHit();
            RefreshShop();
        }

        // Gross receipts only: purchases, save loads and offline catch-up never enter this window.
        readonly System.Collections.Generic.Queue<(float time,double amount)> incomeWindow=new();

        void RecordIncome(double amount)
        {
            if (amount>0) incomeWindow.Enqueue((clock,amount));
        }

        double RecentIncome()
        {
            while (incomeWindow.Count>0 && clock-incomeWindow.Peek().time>=1f) incomeWindow.Dequeue();
            double sum=0;
            foreach (var sample in incomeWindow) sum+=sample.amount;
            return sum;
        }

        void FitBalance()
        {
            balance.fontSize=58;
            FitLabel(balance,balance.rectTransform.sizeDelta.x-6);
            balanceUnit.rectTransform.anchoredPosition=new Vector2(balance.preferredWidth+12,-4);
        }

        void RefreshHit()
        {
            if (cupStatus)
            {
                string status=run.levels[Cup]==0 ? ToolHints[Cup] : $"灵感菇最多还需 {run.UntilCrystal} 次";
                Fit(cupStatus,status,20,14);
                cupStatus.color=run.levels[Cup]>0 && run.UntilCrystal==1 ? Gold : Note;
            }
            string amount=Number(run.stones);
            if (balance.text!=amount)
            {
                balance.text=amount;
                FitBalance();
            }
            distance.text="石头 +"+RateLabel(RecentIncome())+"/秒 · 下层还差 "+Number(System.Math.Ceiling(run.Next-run.total));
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

        void AnimateLabels()
        {
            if (unlockNotice.gameObject.activeSelf) AnimateUnlockNotice();
            if (message.enabled) ShowToast();
            if (layerNotice.enabled) ShowLayerNotice();
            if (crystalAt>=0) AnimateCrystal();
            if (headline.gameObject.activeSelf) ShowHeadline();
        }

        void ShowToast() => Fly(message,new Vector2(Mathf.Max(173,620-left*.5f),-278),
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
            if(!away) run.savedUtcTicks=System.Math.Max(run.savedUtcTicks,System.DateTime.UtcNow.Ticks);
            music?.Save(flush:false);
            QuarrySave.Write(SaveKey,JsonUtility.ToJson(run));
            saveAt = Time.unscaledTime + 12;
        }
        readonly Vector2[] startAt=new Vector2[LootCount], bends=new Vector2[LootCount];
        readonly int[] lootOre=new int[LootCount];
        readonly float[] oreScale=new float[LootCount];
        readonly float[] flightTime=new float[LootCount];
        readonly System.Random oreVisuals=new();
        float OreRange(float low,float high) => low+(high-low)*(float)oreVisuals.NextDouble();
        readonly float[] arrival=new float[LootCount];
        int lootId;
        float pulse;
        void Launch(Vector2 pos,bool massive,bool perfect,int tier=0,bool rapid=false)
        {
            if (region!=0 && tier>=2) StartOreBurst(pos,tier);
            int combo=ImpactTier;
            int pieces=massive || combo>=2 ? 3 : 2;
            int count=region==0 ? pieces : massive?10:perfect?7:4;
            int palette=Mathf.Min(Ores.Length,2+combo);
            float axis=region==0 ? OreRange(.25f,Mathf.PI-.25f) : 0;
            for (int i=0;i<count;i++)
            {
                int n=lootId;
                lootId=(lootId+1)%LootCount;
                Vector2 start=new Vector2(pos.x,-pos.y);
                flightTime[n]=region==0 ? (rapid?OreRange(.48f,.54f):OreRange(.54f,.62f)) : .58f;
                arrival[n]=clock+flightTime[n]+(region==0 ? (i==0?0:OreRange(0,.032f)) : i*.009f);
                startAt[n]=start;
                lootOre[n]=tier;
                if(region!=0)
                {
                    bends[n]=start+new Vector2(Random.Range(-260,230),Random.Range(85,365));
                    continue;
                }

                // The first ore is the real drop. The others are display-only.
                if(i>0) lootOre[n]=(tier+palette-i)%palette;
                // Bias the spray upward, without snapping to sectors or a common radius.
                Vector2 offset=default;
                for(int attempt=0;attempt<5;attempt++)
                {
                    float angle=axis+OreRange(-1.95f,1.95f);
                    float reach=OreRange(56,84+combo*10);
                    offset=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*.82f)*reach;
                    bool crowded=false;
                    for(int j=1;j<=i;j++)
                        if((offset-bends[(n+LootCount-j)%LootCount]).sqrMagnitude<58*58) crowded=true;
                    if(!crowded) break;
                }
                bends[n]=offset;
                oreScale[n]=(i==0?OreRange(1f,1.14f):OreRange(.78f,.98f))*(rapid?.92f:1);
            }
        }

        void AnimateJackpot(float dt)
        {
            AnimateFlights();
            pulse=Mathf.Max(0,pulse-dt);
            loot.Clear();
            DrawOreBurst();
            Vector2 destination=world.InverseTransformPoint(balanceRow.TransformPoint(
                new Vector2(balanceRow.rect.xMin+balance.preferredWidth*.5f,0)));
            for(int i=0;i<LootCount;i++)
            {
                if (arrival[i]<=0) continue;
                float t=1-(arrival[i]-clock)/flightTime[i];
                if (t<0) continue;
                if (t>=1) { arrival[i]=0; if (pulse<=0) pulse=.15f; continue; }
                int tier=lootOre[i];
                Vector2 p;
                float size;
                if (region==0)
                {
                    // Launch fast, hang briefly, then sweep the intact ore into the balance.
                    float scale=actors.localScale.x;
                    float open=1-Mathf.Pow(1-Mathf.Clamp01(t/.37f),4);
                    float fly=Mathf.Clamp01((t-.51f)/.49f);
                    float u=fly*fly;
                    Vector2 spread=startAt[i]+scale*(bends[i]*open+Vector2.up*(119*t*(1-2.35f*t)));
                    p=Vector2.Lerp(spread,destination,u)+Vector2.up*(250*u*(1-u)*scale);
                    float pop=Mathf.SmoothStep(.45f,1.15f,t/.16f)-.15f*Mathf.SmoothStep(0,1,(t-.16f)/.18f);
                    size=(44+tier*1.5f)*oreScale[i]*scale*pop*(1-.74f*fly);
                    Color glow=tier==0 ? Cyan : OreColors[tier];
                    glow.a=(.34f+.04f*tier)*(1-fly);
                    loot.Add(p,size*1.5f,0,glow,LightUV);
                    loot.Add(p,size,.46f*Mathf.Sin(i*2.4f+t*6),White,OreTile(tier));
                    continue;
                }
                p=startAt[i]*((1-t)*(1-t))+bends[i]*(2*t*(1-t))+destination*(t*t);
                size=(38+tier*4)*(.25f+.85f*Mathf.Sin(t*Mathf.PI));
                if (tier>0) loot.Add(p,size*1.65f,0,OreGlow[tier],LightUV);
                loot.Add(p,size,t*4.54f,Color.white,OreTile(tier));
            }
            float bump=Mathf.Sin(Mathf.PI*pulse/.15f);
            balance.color=Color.Lerp(Gold,White,.85f*bump);
            balance.rectTransform.anchoredPosition=new Vector2(0,-4+3*bump);
        }

        bool away, lostFocus, paused;
        double backgroundIncome;

#if UNITY_WEBGL && !UNITY_EDITOR
        bool pageHidden;

        [UnityEngine.Scripting.Preserve]
        public void SetPageHidden(int hidden)
        {
            pageHidden=hidden!=0;
            UpdatePresence();
        }
#endif

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        float nextBackgroundHit;
        System.IntPtr gameWindow;
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern System.IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool IsIconic(System.IntPtr window);
#endif

        void OnApplicationFocus(bool focus)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (focus) gameWindow=GetActiveWindow();
#endif
            lostFocus=!focus;
            if (lostFocus)
            {
                pendingTap=null;
                miningHold=null;
            }
            UpdatePresence();
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            // The modeless picker only takes focus. Keep the regular autosave timer.
            if (music?.PickingMusic==true) return;
#endif
            if (lostFocus && !away) Save();
        }

        void OnApplicationPause(bool value)
        {
            paused=value;
            UpdatePresence();
        }

        void BankBackground()
        {
            backgroundIncome+=run.SettleIdle(System.DateTime.UtcNow.Ticks,false);
            Save();
        }

        void UpdatePresence()
        {
            // Losing input focus alone does not hide a desktop window or web canvas.
            bool leaving=paused;
#if UNITY_WEBGL && !UNITY_EDITOR
            leaving |= pageHidden;
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            leaving |= lostFocus && gameWindow!=System.IntPtr.Zero && IsIconic(gameWindow);
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            leaving |= lostFocus;
#endif
            if(run==null || leaving==away) return;
            if(leaving)
            {
                pendingTap=null;
                miningHold=null;
                Save();
                away=true;
                return;
            }

            backgroundIncome+=run.SettleIdle(System.DateTime.UtcNow.Ticks,false);
            incomeWindow.Clear();
            away=false;
            Save();
        }

        void ShowIncome(string source,double amount)
        {
            Toast(source+"收益 +"+Number(amount));
        }

        void OnApplicationQuit() => SaveOnExit();

        void SaveOnExit()
        {
            if(away) BankBackground();
            else Save();
        }

        void OnDestroy()
        {
            if(!Application.isPlaying) return;
            SaveOnExit();
            ResetNotices();
            foreach(var skin in skins) if(skin) Destroy(skin);
            ui?.Dispose();
            music?.Dispose();
#if !UNITY_WEBGL || UNITY_EDITOR
            if(songFont) Destroy(songFont);
#endif
            sound?.Dispose();
            if (mineral) Destroy(mineral);
        }
    }
}