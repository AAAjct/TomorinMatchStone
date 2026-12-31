using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        QuarryMusic music;
        const int MusicWidth=432, PlayerWidth=750, PlayerMargin=12;
        Action<int> hudVolume,boxVolume;
        RectTransform transport, timeline, list;
        Action<float> hudProgress,boxProgress;
        Image hudPlay,boxPlay;
        Text hudMode,boxMode,nowPlaying,hudTitle;
        const int SongStride=78, VisibleSongs=6;
        const int ListTop=158, ListHeight=VisibleSongs*SongStride+2;
        float volumeSaveAt;
        sealed class SongRow
        {
            public QuarryMusic.Track track;
            public RectTransform rect,remove;
            public QuarryButton button;
            public Text number,title;
            public int slot=-1;
            public Tween slide;
        }
        readonly System.Collections.Generic.List<SongRow> songRows=new();
        SongRow draggedSong;
        int dropSlot;
        float songPointerY, songGrabY;
        bool SortingSong => draggedSong!=null && draggedSong.rect;
        Image emptySongs;
        int songWidth;
        int highlighted=-1;
        string lastTapId;
        float lastTapAt;
        ScrollRect songScroll;
        Scrollbar songBar;

        System.Collections.IEnumerator Start()
        {
            // Let the first frame render before taking the playlist snapshot.
            yield return null;
            if(music!=null && music.tracks.Count>0) music.Refresh(null);
        }

        void InitMusic()
        {
            if(music==null) music=QuarryMusic.Load(this);
            music.changed=Songs;
            sound.Volume=music.OutputEffects*.01f;
        }

        static void StretchWidth(RectTransform rect,float right)
        {
            rect.anchorMax=Vector2.one;
            rect.sizeDelta=new Vector2(-rect.anchoredPosition.x-right,rect.sizeDelta.y);
        }

        static void PinRight(RectTransform rect,float offset)
        {
            rect.anchorMin=rect.anchorMax=Vector2.one;
            rect.anchoredPosition=new Vector2(-offset,rect.anchoredPosition.y);
        }

        void MakeMusic()
        {
            transport=Area(field,"Playback Controls",0,0,PlayerWidth,58);
            hudVolume=PlayerControls(transport,out hudPlay,out hudMode);
            hudProgress=Timeline(field,0,0,PlayerWidth,out hudTitle);
            timeline=(RectTransform)hudTitle.transform.parent;
        }

        void ShowMusicVolume(int value)
        {
            hudVolume(value);
            if(nowPlaying) boxVolume(value);
        }

        Action<int> PlayerControls(Transform parent,out Image toggle,out Text mode)
        {
            Controls(parent,out toggle,out mode);
            const int volumeWidth=PlayerWidth-MusicWidth-10;
            var volume=ui.Box(parent,MusicWidth+10,0,volumeWidth,58,Panel,"Frame");
            volume.name="Music Volume";
            StretchWidth(volume.rectTransform,0);
            volume.gameObject.AddComponent<MusicVolumeWheel>().adjust=ScrollVolume;
            var mute=ui.Box(volume.transform,0,0,44,58,Clear);
            mute.name="Speaker";
            var speaker=ui.Box(mute.transform,10,13,32,32,White);
            music.RememberVolume();
            Bind(mute,()=>{
                music.ToggleMute();
                ShowMusicVolume(music.volume);
            });
            var value=ui.Label(volume.transform,"",volumeWidth-70,0,62,58,21,Gold);
            PinRight(value.rectTransform,70);
            return VolumeTrack(volume.transform,44,0,volumeWidth-114,58,value,true,speaker,true);
        }

        void Controls(Transform parent,out Image toggle,out Text mode)
        {
            Text Key(string label,int x,int w,Action click,int size=24)
            {
                var key=Button(parent,x,0,w,58,Blue,()=>{ if(SortingSong) return; sound.Toggle(); click(); });
                key.name=x==0?"Previous Track":x==164?"Next Track":"Playback Mode";
                return ui.Label(key.transform,label,0,-2,w,58,size,White);
            }
            Key("|◀",0,72,()=>music.Step(-1));
            var play=Button(parent,82,0,72,58,Blue,()=>{ if(SortingSong) return; sound.Toggle(); music.Toggle(); });
            play.name="Play Pause";
            toggle=ui.Box(play.transform,24,15,24,24,White);
            Key("▶|",164,72,()=>music.Step(1));
            var restart=Button(parent,246,0,72,58,Blue,()=>{ if(SortingSong) return; sound.Toggle(); music.Play(music.Index); });
            restart.name="Restart Track";
            ui.Box(restart.transform,22,13,28,28,White,"Restart");
            mode=Key("",328,104,music.Cycle,21);
            mode.color=Cyan;        }

        Action<float> Timeline(Transform parent,int left,int top,int width,out Text title)
        {
            const float padding=24;
            var panel=ui.Box(parent,left,top,width,80,Panel,"Frame");
            panel.name="Now Playing";
            title=SongTitle(panel.transform,"",100,2,width-200,TextAnchor.MiddleCenter);
            title.name="Track Title";
            title.rectTransform.sizeDelta=new Vector2(width-200,40);
            title.alignByGeometry=true;
            StretchWidth(title.rectTransform,100);
            var track=ui.Box(panel.transform,0,36,width,44,Clear);
            track.name="Track Progress";
            track.raycastTarget=true;
            StretchWidth(track.rectTransform,0);
            StretchWidth(ui.Box(track.transform,padding,18,0,8,Ink).rectTransform,padding);
            float Length() => track.rectTransform.rect.width-2*padding;
            var fill=ui.Box(track.transform,24,18,0,8,Cyan).rectTransform;
            var knob=ui.Box(track.transform,10,8,28,28,Color.white);
            knob.sprite=ui.sliderKnob;

            Text Stamp(int i,TextAnchor align)
            {
                var label=ui.Label(panel.transform,"0:00",i==0?20:width-96,2,76,40,21,
                    i==0?Color.white:Pale,align);
                label.alignByGeometry=true;
                label.horizontalOverflow=HorizontalWrapMode.Wrap;
                label.verticalOverflow=VerticalWrapMode.Truncate;
                label.resizeTextForBestFit=true;
                label.resizeTextMinSize=12;
                label.resizeTextMaxSize=21;
                return label;
            }
            var elapsed=Stamp(0,TextAnchor.MiddleLeft);
            var total=Stamp(1,TextAnchor.MiddleRight);
            PinRight(total.rectTransform,96);
            int lastSecond=-1,lastLength=-1;
            static string TimeLabel(int seconds) => $"{seconds/60}:{seconds%60:00}";
            void Draw(float fraction)
            {
                float x=Length()*fraction;
                fill.sizeDelta=new Vector2(x,8);
                knob.rectTransform.anchoredPosition=new Vector2(10+x,-8);
                int second=Mathf.FloorToInt(fraction*music.duration);
                int end=Mathf.FloorToInt(music.duration);
                if(second!=lastSecond) elapsed.text=TimeLabel(lastSecond=second);
                if(end!=lastLength) total.text=TimeLabel(lastLength=end);
            }
            var drag=track.gameObject.AddComponent<MusicDrag>();
            string seeking=null;
            float preview=0;
            drag.move=p=>{
                if(music.duration<=0) return;
                seeking=music.current;
                preview=Mathf.Clamp01((p.x-padding)/Length());
                Draw(preview);
            };
            drag.finish=()=>{
                if(seeking==music.current) { music.Seek(preview); sound.Toggle(); }
                seeking=null;
            };
            return fraction=>{ if(seeking==null) Draw(fraction); };
        }

        void ScrollVolume(int delta)
        {
            int value=Mathf.Clamp(music.volume+delta,0,100);
            if(value==music.volume) return;
            music.SetVolume(value);
            music.RememberVolume();
            ShowMusicVolume(value);
            volumeSaveAt=Time.unscaledTime+.35f;
        }

        void UpdateMusic()
        {
            if(SortingSong) UpdateSongDrag(Time.unscaledDeltaTime);
            if(volumeSaveAt>0 && Time.unscaledTime>=volumeSaveAt)
            {
                volumeSaveAt=0;
                music.Save();
            }
            music.Tick();
            DrawPlayer();
        }

        void DrawPlayer()
        {
            var icon=music.playing?ui.pauseIcon:ui.playIcon;
            float progress=music.duration>0?Mathf.Clamp01(music.position/music.duration):0;
            hudProgress(progress);
            hudPlay.sprite=icon;
            hudMode.text=music.Mode;
            int index=music.Index;
            var titleText=index<0?null:music.tracks[index].title;
            hudTitle.text=string.IsNullOrWhiteSpace(titleText)?"滚木音乐":titleText;
            if(!nowPlaying) return;
            boxProgress(progress);
            boxPlay.sprite=icon;
            boxMode.text=music.Mode;
            if(index!=highlighted) LayoutSongs();
            bool failed=index>=0 && music.failed;
            var title=music.Exhausted?"没有可播放的歌曲，点击播放重试":failed?"无法操作，请检查文件":hudTitle.text;
            if(nowPlaying.text!=title) nowPlaying.text=title;
            nowPlaying.color=failed?Color.red:Color.white;
        }

        void VolumeBar(Transform panel,int y,bool bgm)
        {
            ui.Label(panel,bgm?"音乐":"音效",34,y,104,64,24,White);
            var value=ui.Label(panel,"",520,y,108,64,23,Gold);
            var mute=ui.Box(panel,132,y,52,64,Clear);
            mute.name=bgm?"Music Speaker":"Effects Speaker";
            var speaker=ui.Box(mute.transform,10,16,32,32,White);
            var refresh=VolumeTrack(panel,188,y,326,64,value,bgm,speaker);
            Bind(mute,()=>{
                if(bgm)
                {
                    music.ToggleMute();
                    ShowMusicVolume(music.volume);
                    refresh(music.volume);
                }
                else
                {
                    music.ToggleEffectsMute();
                    sound.Volume=music.OutputEffects*.01f;
                    refresh(music.effects);
                }
            });
        }

        Action<int> VolumeTrack(Transform panel,int x,int y,int width,int height,Text value,bool bgm,Image speaker,bool stretch=false)
        {
            const float radius=14;
            int center=height/2;
            var track=ui.Box(panel,x,y,width,height,Clear);
            track.name=bgm?"Music Slider":"Effects Slider";
            track.raycastTarget=true;
            if(stretch) StretchWidth(track.rectTransform,70);
            StretchWidth(ui.Box(track.transform,radius,center-6,0,12,Ink).rectTransform,radius);
            var fill=ui.Box(track.transform,radius,center-6,0,12,Cyan).rectTransform;
            var thumb=ui.Box(track.transform,0,center-14,28,28,Gold);
            thumb.sprite=ui.sliderKnob;
            void Set(int v)
            {
                float fraction=v*.01f;
                fill.anchorMax=new Vector2(fraction,1);
                fill.sizeDelta=new Vector2(-2*radius*fraction,12);
                thumb.rectTransform.anchorMin=thumb.rectTransform.anchorMax=fill.anchorMax;
                thumb.rectTransform.anchoredPosition=new Vector2(-2*radius*fraction,radius-center);
                value.text=v+"%";
                speaker.sprite=ui.SpeakerIcon(bgm?music.OutputVolume:music.OutputEffects);
            }
            Set(bgm?music.volume:music.effects);
            var drag=track.gameObject.AddComponent<MusicDrag>();
            drag.move=p=>{
                float length=track.rectTransform.rect.width-2*radius;
                int v=Mathf.Clamp(Mathf.RoundToInt((p.x-radius)*100f/length),0,100);
                if(bgm) music.SetVolume(v);
                else { music.SetEffects(v); sound.Volume=music.OutputEffects*.01f; }
                if(!stretch) Set(v);
                if(bgm) ShowMusicVolume(v);
            };
            drag.finish=()=>{
                if(bgm) music.RememberVolume();
                music.Save();
                sound.Toggle();
            };
            return Set;
        }

        void MakeBoxPlayer(RectTransform panel)
        {
            var player=Area(panel,"Music Player",PlayerMargin,ListTop+ListHeight+14,PlayerWidth,148);
            player.localScale=Vector3.one*((panel.rect.width-2*PlayerMargin)/PlayerWidth);
            var controls=Area(player,"Playback Controls",0,0,PlayerWidth,58);
            boxVolume=PlayerControls(controls,out boxPlay,out boxMode);
            boxProgress=Timeline(player,0,68,PlayerWidth,out nowPlaying);
        }

        void MusicBox()
        {
            var panel=Open("音乐盒",740,802);
            ui.Label(panel,"播放列表",30,82,186,56,28,White,TextAnchor.MiddleLeft);
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID || UNITY_WEBGL
            ActionButton(panel,"导入文件夹",360,82,162,()=>{ sound.Toggle(); music.Import(true); });
#endif
            ActionButton(panel,"刷新",214,82,130,()=>{
                sound.Toggle();
                if(music.Checking) { Toast("正在检查播放列表"); return; }
                if(music.tracks.Count>0) Toast("正在检查播放列表");
                music.Refresh(count=>{
                    Toast(count<0?"检查失败":count==0?"没有发现失效歌曲":$"已移除 {count} 首失效歌曲");
                    DrawPlayer();
                });
            });
            ActionButton(panel,"导入音乐",538,82,172,()=>{ sound.Toggle(); music.Import(); },true);
            MakePlaylist(panel);
        }

        void MakePlaylist(RectTransform panel)
        {
            var view=ui.Box(panel,30,ListTop,680,ListHeight,Ink);
            view.raycastTarget=true;
            view.gameObject.AddComponent<RectMask2D>();
            songScroll=view.gameObject.AddComponent<QuarryListScroll>();
            songScroll.viewport=view.rectTransform;
            songScroll.content=list=Area(view.transform,"Playlist",0,0,680,ListHeight);
            songScroll.horizontal=false;
            songScroll.movementType=ScrollRect.MovementType.Clamped;
            songScroll.scrollSensitivity=44;
            view.gameObject.AddComponent<QuarryListWheel>();
            var rail=ui.Box(panel,670,ListTop,40,ListHeight,Clear);
            rail.raycastTarget=true;
            rail.gameObject.AddComponent<QuarryListWheel>().forwardTo=songScroll;
            ui.Box(rail.transform,18,0,4,ListHeight,Ink);
            // The entire transparent handle is draggable, but only its centre stripe is drawn.
            var thumb=Area(rail.transform,"Handle",0,0,0,0);
            var stripe=ui.Box(thumb,0,0,10,0,Cyan).rectTransform;
            stripe.anchorMin=new Vector2(.5f,0);
            stripe.anchorMax=new Vector2(.5f,1);
            stripe.pivot=new Vector2(.5f,1);
            songBar=rail.gameObject.AddComponent<Scrollbar>();
            songBar.navigation=new Navigation { mode=Navigation.Mode.None };
            songBar.transition=Selectable.Transition.None;
            songBar.handleRect=thumb;
            songBar.direction=Scrollbar.Direction.BottomToTop;
            songScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            MakeBoxPlayer(panel);
            songRows.Clear();
            emptySongs=null;
            songWidth=0;
            var scroll=songScroll;
            scroll.onValueChanged.AddListener(_=>{
                if(scroll!=songScroll) return;
                lastTapId=null;
                LayoutSongs();
            });
            Songs();
            float offset=music.Index*SongStride+41-songScroll.viewport.rect.height*.5f;
            float range=Mathf.Max(0,list.rect.height-songScroll.viewport.rect.height);
            list.anchoredPosition=Vector2.up*Mathf.Clamp(offset,0,range);
            if(range>0) songBar.SetValueWithoutNotify(1-list.anchoredPosition.y/range);
            LayoutSongs();
            UpdateMusic();
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        Font songFont;
#endif
        Text SongTitle(Transform parent,string title,int x,int y,int w,TextAnchor align)
        {
            var label=ui.Label(parent,title,x,y,w,64,24,Color.white,align);
#if !UNITY_WEBGL || UNITY_EDITOR
            if(!songFont) songFont=Font.CreateDynamicFontFromOSFont(
                new[]{"Microsoft YaHei","微软雅黑","PingFang SC","Noto Sans CJK SC","Noto Sans SC","Roboto","Yu Gothic","Malgun Gothic","Arial"},24);
            if(songFont) label.font=songFont;
#endif
            label.supportRichText=false;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;
            label.verticalOverflow=VerticalWrapMode.Truncate;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=16;
            label.resizeTextMaxSize=24;
            return label;
        }

        static readonly Color CurrentSong=Hex("276E69");
        void Songs()
        {
            if(!list) return;
            draggedSong=null;
            const int stride=SongStride;

            highlighted=-1;
            int used=music.tracks.Count*stride+2;
            bool overflow=used>ListHeight;
            int w=overflow?640:680;
            if(songWidth!=w)
            {
                foreach(var row in songRows)
                {
                    row.rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,w-12);
                    row.title.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,w-240);
                    row.remove.anchoredPosition=new Vector2(w-86,-4);
                }
                if(emptySongs) emptySongs.gameObject.SetActive(!overflow);
                songWidth=w;
            }
            songScroll.verticalScrollbar=overflow?songBar:null;
            songBar.gameObject.SetActive(overflow);
            songScroll.viewport.sizeDelta=new Vector2(w,ListHeight);
            list.sizeDelta=new Vector2(w,Mathf.Max(ListHeight,used));
            songScroll.StopMovement();
            list.anchoredPosition=Vector2.up*Mathf.Clamp(list.anchoredPosition.y,0,list.sizeDelta.y-ListHeight);
            if(!overflow)
            {
                if(!emptySongs) emptySongs=ui.Box(list,0,0,w,ListHeight,Clear);
                emptySongs.rectTransform.anchoredPosition=Vector2.down*used;
                emptySongs.rectTransform.sizeDelta=new Vector2(w,ListHeight-used);
                if(!emptySongs.GetComponent<QuarryButton>()) Bind(emptySongs,()=>{
                    float now=Time.unscaledTime;
                    if(lastTapId=="" && now-lastTapAt<.4f) { lastTapId=null; music.Import(); }
                    else { lastTapId=""; lastTapAt=now; }
                });
            }
            lastTapId=null;
            LayoutSongs();
        }

        // Reuse the visible rows plus a small scroll margin and the dragged row.
        void LayoutSongs()
        {
            if(!list || songWidth==0) return;
            highlighted=music.Index;
            int first=Mathf.Max(0,Mathf.FloorToInt(list.anchoredPosition.y/SongStride)-1);
            int end=Mathf.Min(first+VisibleSongs+3,music.tracks.Count);
            int from=draggedSong==null?-1:music.tracks.IndexOf(draggedSong.track);
            int TrackAt(int slot)
            {
                if(from<0) return slot;
                if(slot==dropSlot) return from;
                if(slot>=from && slot<dropSlot) return slot+1;
                if(slot<=from && slot>dropSlot) return slot-1;
                return slot;
            }
            foreach(var row in songRows)
            {
                if(row==draggedSong || row.track==null) continue;
                bool visible=false;
                for(int i=first;i<end;i++)
                    if(music.tracks[TrackAt(i)]==row.track) { visible=true; break; }
                if(visible) continue;
                row.slide?.Kill();
                row.track=null;
                row.slot=-1;
                row.rect.gameObject.SetActive(false);
            }
            for(int slot=first;slot<end;slot++)
            {
                int index=TrackAt(slot);
                if(index==from) continue;
                var track=music.tracks[index];
                SongRow row=null,free=null;
                foreach(var item in songRows)
                {
                    if(item.track==track) row=item;
                    if(item.track==null) free=item;
                }
                row??=free??MakeSongRow();
                if(row.track!=track)
                {
                    row.track=track;
                    row.title.text=track.title;
                    row.rect.gameObject.SetActive(true);
                }
                bool active=index==highlighted;
                row.button.Paint(active?CurrentSong:Blue);
                if(row.slot==slot) continue;
                row.number.text=(slot+1).ToString();
                float y=-6-slot*SongStride;
                row.slide?.Kill();
                if(row.slot==-1) row.rect.anchoredPosition=new Vector2(6,y);
                else row.slide=row.rect.DOAnchorPosY(y,.19f).SetEase(Ease.OutCubic)
                    .SetUpdate(true).SetLink(row.rect.gameObject);
                row.slot=slot;
            }
            if(draggedSong!=null) draggedSong.rect.SetAsLastSibling();
        }

        // Keep scrolling even when the pointer rests against the viewport edge.
        void UpdateSongDrag(float dt)
        {
            const float edge=SongStride*.75f;
            float direction=Mathf.Clamp((songPointerY-Mathf.Clamp(songPointerY,edge,ListHeight-edge))/edge,-1,1);
            songScroll.StopMovement();
            float offset=Mathf.Clamp(list.anchoredPosition.y+direction*SongStride*8*dt,0,list.rect.height-ListHeight);
            list.anchoredPosition=Vector2.up*offset;
            // The grab point stays fixed in viewport space while the content scrolls below it.
            float y=Mathf.Clamp(offset+songPointerY-songGrabY,6,6+(music.tracks.Count-1)*SongStride);
            draggedSong.rect.anchoredPosition=new Vector2(6,-y);
            int target=Mathf.Clamp(Mathf.FloorToInt((y-6)/SongStride+.5f),0,music.tracks.Count-1);
            if(target!=dropSlot) { dropSlot=target; LayoutSongs(); }
        }

        SongRow MakeSongRow()
        {
            int w=songWidth;
            var row=new SongRow();
            songRows.Add(row);
            row.button=Button(list,6,6,w-12,70,Blue,()=>{
                if(SortingSong) return;
                sound.Toggle();
                float now=Time.unscaledTime;
                if(lastTapId==row.track.id && now-lastTapAt<.4f)
                {
                    music.Play(music.tracks.IndexOf(row.track));
                    lastTapId=null;
                }
                else { lastTapId=row.track.id; lastTapAt=now; }
            });
            var rect=row.rect=(RectTransform)row.button.transform;
            // Only the grip owns reordering. Drags on the title or delete button bubble to the list.
            var grip=ui.Box(rect,0,0,80,70,Clear);
            grip.raycastTarget=true;
            for(int line=0;line<3;line++) ui.Box(grip.transform,23,23+line*9,36,4,Cyan);
            row.number=ui.Label(rect,"",80,0,52,66,20,Pale);
            row.title=SongTitle(rect,"",148,0,w-240,TextAnchor.MiddleLeft);
            var remove=Button(rect,w-86,4,66,60,Panel,()=>{ if(SortingSong) return; sound.Slide(); music.Remove(row.track); });
            row.remove=(RectTransform)remove.transform;
            ui.Box(remove.transform,17,12,32,32,Hex("FF7775"),"Trash");
            var drag=grip.gameObject.AddComponent<MusicDrag>();
            drag.space=songScroll.viewport;
            drag.move=p=>{
                if(draggedSong!=null && draggedSong!=row) return;
                if(draggedSong==null)
                {
                    draggedSong=row;
                    songGrabY=drag.grabY;
                    row.slide?.Kill();
                    row.slot=-2;
                    dropSlot=-1;
                    lastTapId=null;
                    row.button.Paint(Steel);
                }
                songPointerY=-p.y;
                UpdateSongDrag(0);
            };
            drag.finish=()=>{
                if(draggedSong!=row) return;
                draggedSong=null;
                int from=music.tracks.IndexOf(row.track);
                if(from<0 || dropSlot<0 || dropSlot>=music.tracks.Count) { Songs(); return; }
                if(from==dropSlot) LayoutSongs();
                else { music.Move(from,dropSlot); sound.Toggle(); }
            };
            return row;
        }
    }

    sealed class MusicVolumeWheel : MonoBehaviour,IScrollHandler
    {
        public Action<int> adjust;
        float remainder;

        public void OnScroll(PointerEventData e)
        {
            if(e.scrollDelta.y==0) return;
            var module=e.currentInputModule;
            float ticks=module ? module.ConvertPointerEventScrollDeltaToTicks(e.scrollDelta).y : e.scrollDelta.y;
            remainder+=ticks*5;
            int delta=(int)remainder;
            remainder-=delta;
            if(delta!=0) adjust(delta);
            e.Use();
        }
    }

    sealed class MusicDrag : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler,IInitializePotentialDragHandler
    {
        public RectTransform space;
        public Action<Vector2> move;
        public Action finish;
        public float grabY { get; private set; }
        int pointerId;
        bool pressed, moved;
        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if(!space || e.button!=PointerEventData.InputButton.Left) return;
            var scroll=space.GetComponentInParent<QuarryListScroll>();
            if(!scroll || scroll.velocity.y==0) return;
            // Catch a moving playlist instead of picking up a song for reordering.
            pressed=false;
            e.pointerDrag=scroll.gameObject;
            scroll.OnInitializePotentialDrag(e);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left) return;
            if(space)
            {
                e.eligibleForClick=false;
                if(pressed) return;
                pointerId=e.pointerId;
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                    e.position,e.pressEventCamera,out var grab);
                grabY=-grab.y;
            }
            pressed=true;
            moved=false;
            // Sliders respond immediately. The reorder grip waits for the drag threshold.
            if(!space) OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if(!pressed || e.button!=PointerEventData.InputButton.Left) return;
            if(space && e.pointerId!=pointerId) return;
            if(space) e.eligibleForClick=false;
            moved=true;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(space?space:(RectTransform)transform,
                    e.position,e.pressEventCamera,out var point)) move(point);
        }
        public void OnPointerUp(PointerEventData e)
        {
            if(!pressed || e.button!=PointerEventData.InputButton.Left) return;
            if(space && e.pointerId!=pointerId) return;
            // Release can arrive at a different position from the final drag event.
            if(space && moved) OnDrag(e);
            pressed=false;
            if(moved) finish();
        }
    }
}
