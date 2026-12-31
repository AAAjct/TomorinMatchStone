using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

namespace PenguinQuarry
{
    // The native players keep a snapshot of the queue so completion still works while Unity sleeps.
    [Serializable]
    sealed class QuarryMusic
    {
        [Serializable] public class Track { public string id, title; }
        [Serializable] class State
        {
            public string id;
            public bool playing, error;
            public float position, duration;
            public Track[] added;
            public bool checkedFiles, playbackError;
            public string[] missing;
            public string[] order;
        }

        internal const string Key="Quarry.Music.v1";
        public List<Track> tracks=new List<Track>();
        public string current;
        public int mode, volume=35, effects=100;
        [SerializeField] int restoreVolume=35;
        [SerializeField] bool musicMuted, effectsMuted;
        [SerializeField] int restoreEffects=100;
        public int OutputEffects => effectsMuted ? 0 : effects;

        public void SetEffects(int value)
        {
            if(effects>0) restoreEffects=effects;
            effects=value;
            effectsMuted=false;
        }

        public void ToggleEffectsMute()
        {
            if(effects==0) SetEffects(restoreEffects);
            else effectsMuted=!effectsMuted;
            Save();
        }

        public int OutputVolume => musicMuted ? 0 : volume;

        public void SetVolume(int value)
        {
            musicMuted=false;
            volume=value;
            ApplyVolume();
        }

        public void RememberVolume()
        {
            if(volume>0) restoreVolume=volume;
        }

        public void ToggleMute()
        {
            RememberVolume();
            if(volume==0) SetVolume(restoreVolume);
            else
            {
                musicMuted=!musicMuted;
                ApplyVolume();
            }
            Save();
        }

        // IDs before the current song have already played. Never shuffle the visible list.
        public List<string> order=new List<string>();
        readonly System.Random random=new System.Random();
        public bool paused;
        public float position,duration;
        bool deferred;
        public bool playing { get; private set; }
        public bool failed { get; private set; }
        [NonSerialized] public Action changed;
        public int Index => tracks.FindIndex(t=>t.id==current);
        public string Mode => mode==1?"单曲循环":mode==2?"随机播放":"顺序播放";
        public float Gain => OutputVolume*.01f;

        public static QuarryMusic ReadPlaylist()
        {
            var box=new QuarryMusic();
            string json=QuarrySave.Read(Key);
            if(json!=null) JsonUtility.FromJsonOverwrite(json,box);
            box.tracks.RemoveAll(t=>t.id=="builtin");
            box.order.Remove("builtin");
            return box;
        }

        public static QuarryMusic Load(QuarryGame game)
        {
            var box=ReadPlaylist();
            box.Init(game);
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_WEBGL || UNITY_STANDALONE)
            box.ReadProgress();
#endif
            box.Restore();
            return box;
        }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_WEBGL || UNITY_STANDALONE)
        void ReadProgress()
        {
#if UNITY_ANDROID
            string json=bridge.CallStatic<string>("progress");
#elif UNITY_WEBGL
            string json=QuarryMusicProgress();
#else
            string json=PlayerPrefs.GetString(ProgressKey);
#endif
            if(string.IsNullOrEmpty(json)) return;
            State state;
            try { state=JsonUtility.FromJson<State>(json); }
            catch(ArgumentException) { return; }
            if(state==null || !(state.duration>0 && state.position>=0 && state.position<state.duration)
                || !tracks.Exists(t=>t.id==state.id)) return;
            current=state.id;
            position=state.position;
            duration=state.duration;
            paused=!state.playing;
        }
#endif

        void Restore()
        {
            if(Index<0)
            {
                current=tracks.Count==0?"":tracks[0].id;
                position=duration=0;
            }
            if(tracks.Count==0) paused=true;
            Sync(persist:false);
            playing=failed=false;
            deferred=paused;
            if(!paused) StartCurrent();
        }

        Track[] checking;
        Action<int> onChecked;
        public bool Checking => checking!=null;

        float nextPathCheck;
        readonly HashSet<string> rejected=new HashSet<string>(FileNames);
        bool playbackError;
        public bool Exhausted { get; private set; }

        void PlaybackFailed()
        {
            if(paused || deferred) return;
            playing=false;
            failed=playbackError=true;
        }

        void SkipRejected()
        {
            bool randomOrder=mode==2 && order.Count==tracks.Count;
            int cursor=randomOrder?order.IndexOf(current):Index;
            for(int i=1;i<tracks.Count;i++)
            {
                int slot=(cursor+i)%tracks.Count;
                string candidate=randomOrder?order[slot]:tracks[slot].id;
                if(rejected.Contains(candidate)) continue;
                current=candidate;
                position=duration=0;
                StartCurrent();
                return;
            }
            deferred=paused=failed=Exhausted=true;
            playing=playbackError=false;
            position=duration=0;
            Send("stop","");
            Save();
        }

        // Count an attempt as successful only once playback actually advances.
        void Played()
        {
            if(rejected.Count==0) return;
            rejected.Clear();
            Save();
        }

        void MonitorCurrent()
        {
            if(paused || Checking || tracks.Count==0) return;
            if(playbackError)
            {
                playbackError=false;
                string id=current;
                int slot=Index;
                if(slot<0) return;
                rejected.Add(id);
                BeginCheck(new[]{tracks[slot]},_=>{
                    if(!paused && failed && current==id && rejected.Contains(id)) SkipRejected();
                },id);
                return;
            }
            if(!playing || Time.unscaledTime<nextPathCheck) return;
            nextPathCheck=Time.unscaledTime+5f;
            int index=Index;
            if(index>=0) BeginCheck(new[]{tracks[index]},null,current);
        }

        public void Refresh(Action<int> complete)
        {
            if(Checking) return;
            if(tracks.Count==0) { complete?.Invoke(0); return; }
            BeginCheck(tracks.ToArray(),complete,"");
        }

        void BeginCheck(Track[] snapshot,Action<int> complete,string path)
        {
            checking=snapshot;
            onChecked=complete;
#if (UNITY_ANDROID || UNITY_WEBGL) && !UNITY_EDITOR
            Send("check",path);
#else
            CheckLocal(checking,lifetime.Token);
#endif
        }

#if UNITY_EDITOR || (!UNITY_ANDROID && !UNITY_WEBGL)
        async void CheckLocal(Track[] snapshot,System.Threading.CancellationToken token)
        {
            try
            {
                var missing=await System.Threading.Tasks.Task.Run(()=>FindMissing(snapshot,token),token);
                if(!token.IsCancellationRequested) FinishCheck(missing);
            }
            catch(OperationCanceledException) { }
            catch(Exception ex)
            {
                checking=null;
                onChecked?.Invoke(-1);
                onChecked=null;
                Debug.LogException(ex);
            }
        }

        static HashSet<string> FindMissing(Track[] snapshot,System.Threading.CancellationToken token)
        {
            var missing=new HashSet<string>(FileNames);
            foreach(var track in snapshot)
            {
                token.ThrowIfCancellationRequested();
                string id=track.id;
                if(string.IsNullOrWhiteSpace(id)) { missing.Add(id); continue; }
                string path=id;
                if(id.StartsWith("file:",StringComparison.OrdinalIgnoreCase))
                {
                    if(!Uri.TryCreate(id,UriKind.Absolute,out var uri)) { missing.Add(id); continue; }
                    path=uri.LocalPath;
                }
                try
                {
                    if(!Path.IsPathRooted(path)) { missing.Add(id); continue; }
                    if((File.GetAttributes(path)&FileAttributes.Directory)!=0) missing.Add(id);
                }
                catch(IOException ex) when(ex is FileNotFoundException || ex is DirectoryNotFoundException)
                {
                    // A disconnected drive or network share isn't evidence the song was deleted.
                    if(Directory.Exists(Path.GetPathRoot(path))) missing.Add(id);
                }
                catch(Exception ex) when(ex is IOException || ex is UnauthorizedAccessException) { }
                catch(Exception ex) when(ex is ArgumentException || ex is NotSupportedException) { missing.Add(id); }
            }
            return missing;
        }
#endif

        void FinishCheck(HashSet<string> missing)
        {
            if(!Checking) return;
            var snapshot=checking;
            var complete=onChecked;
            checking=null;
            onChecked=null;
            if(missing.Count==0) { complete?.Invoke(0); return; }
            // Match the original objects so removing and re-importing a path during the check is safe.
            var stale=new HashSet<Track>();
            foreach(var item in snapshot)
                if(missing.Contains(item.id)) stale.Add(item);
            int index=Index;
            bool lost=index>=0 && stale.Contains(tracks[index]);
            string next=null;
            if(lost && mode==2 && order.Count>0)
            {
                int cursor=order.IndexOf(current);
                for(int i=1;i<order.Count;i++)
                {
                    string candidate=order[(cursor+i)%order.Count];
                    if(!missing.Contains(candidate)) { next=candidate; break; }
                }
            }
            int slot=index;
            if(lost)
                for(int i=0;i<index;i++) if(stale.Contains(tracks[i])) slot--;
            int removed=tracks.RemoveAll(stale.Contains);
            if(removed>0)
            {
                var surviving=new HashSet<string>(FileNames);
                foreach(var item in tracks) surviving.Add(item.id);
                order.RemoveAll(id=>!surviving.Contains(id));
                if(lost)
                {
                    if(paused || tracks.Count==0) Send("stop","");
                    current=next ?? (tracks.Count==0?"":tracks[slot%tracks.Count].id);
                    failed=playing=false;
                    deferred=paused=paused || tracks.Count==0;
                    position=duration=0;
                }
                Sync();
                if(lost && !paused)
                {
                    if(rejected.Contains(current)) SkipRejected();
                    else StartCurrent();
                }
                changed?.Invoke();
            }
            complete?.Invoke(removed);
        }

        static StringComparer FileNames =>
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            StringComparer.OrdinalIgnoreCase;
#else
            StringComparer.Ordinal;
#endif

        public void Save(bool flush=true)
        {
            QuarrySave.Write(Key,JsonUtility.ToJson(this),flush);
#if UNITY_STANDALONE && !UNITY_EDITOR
            if(flush) SaveProgress();
#endif
        }

#if UNITY_STANDALONE && !UNITY_EDITOR
        const string ProgressKey="Quarry.Music.Progress.v1";
        float nextProgress;
        internal void SaveProgress()
        {
            nextProgress=Time.unscaledTime+10f;
            if(duration>0 && !string.IsNullOrEmpty(current))
                PlayerPrefs.SetString(ProgressKey,JsonUtility.ToJson(new State {
                    id=current, position=position, duration=duration, playing=!paused
                }));
            else if(PlayerPrefs.HasKey(ProgressKey)) PlayerPrefs.DeleteKey(ProgressKey);
            else return;
            PlayerPrefs.Save();
        }
#endif
        void Sync(bool persist=true)
        {
            if(mode==2 && tracks.Count>0 && !ValidOrder(order)) Shuffle(true);
            string json=JsonUtility.ToJson(this);
            if(persist) QuarrySave.Write(Key,json);
            Send("queue",json);
            ApplyVolume();
        }
        public void ApplyVolume()
        {
            Send("volume",Gain.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        bool ValidOrder(ICollection<string> ids)
        {
            if(ids==null || ids.Count!=tracks.Count) return false;
            var remaining=new HashSet<string>(ids);
            return tracks.TrueForAll(t=>remaining.Remove(t.id));
        }

        void Shuffle(bool keepCurrent)
        {
            order=tracks.ConvertAll(t=>t.id);
            if(order.Count<2) return;
            for(int i=order.Count-1;i>0;i--)
            {
                int j=random.Next(i+1);
                (order[i],order[j])=(order[j],order[i]);
            }
            if(keepCurrent)
            {
                int i=order.IndexOf(current);
                (order[0],order[i])=(order[i],order[0]);
            }
            else if(order.Count>1 && order[0]==current)
            {
                int i=random.Next(1,order.Count);
                (order[0],order[i])=(order[i],order[0]);
            }
        }

        public void Cycle()
        {
            mode=(mode+1)%3;
            if(mode==2) Shuffle(true);
            else order.Clear();
            Sync();
        }
        public void Toggle()
        {
            if(tracks.Count==0) return;
            if(deferred || failed) { rejected.Clear(); StartCurrent(); }
            else
            {
                paused=playing;
                Send(paused?"pause":"resume",paused?"":current);
                playing=!paused;
            }
            Save();
        }

        public void Seek(float fraction)
        {
            if(duration<=0) return;
            position=Mathf.Clamp(fraction*duration,0,Mathf.Max(0,duration-.05f));
            if(!deferred) Send("seek",position.ToString(System.Globalization.CultureInfo.InvariantCulture));
#if (UNITY_ANDROID || UNITY_WEBGL) && !UNITY_EDITOR
            else Send("stop",""); // Discard the old native checkpoint after a paused seek.
#endif
            Save();
        }

        void StartCurrent()
        {
            playbackError=Exhausted=false;
            nextPathCheck=Time.unscaledTime+5f;
            deferred=paused=failed=false;
            playing=true;
            if(position>0) Send("restore",JsonUtility.ToJson(new State{id=current,position=position}));
            else Send("play",current);
        }
        public void Step(int step)
        {
            if(tracks.Count==0) return;
            if(mode!=2) { Play((Index+step+tracks.Count)%tracks.Count); return; }
            if(order.Count!=tracks.Count) Sync();
            int next=order.IndexOf(current)+step;
            if(next>=order.Count)
            {
                Shuffle(false);
                next=0;
                Sync();
            }
            StartTrack(order[(next+order.Count)%order.Count]);
        }
        public void Play(int index)
        {
            if(index<0 || index>=tracks.Count) return;
            string selected=tracks[index].id;
            if(mode==2 && selected!=current)
            {
                // Jump to a requested song without discarding the rest of the round.
                int cursor=order.IndexOf(current);
                int from=order.IndexOf(selected);
                order.RemoveAt(from);
                order.Insert(from<cursor?cursor:cursor+1,selected);
                Sync();
            }
            StartTrack(selected);
        }
        void StartTrack(string id)
        {
            rejected.Clear();
            current=id;
            position=duration=0;
            StartCurrent();
            Save();
        }
        public void Move(int from,int to)
        {
            if(from==to) return;
            var t=tracks[from];
            tracks.RemoveAt(from);
            tracks.Insert(to,t);
            Sync();
            changed?.Invoke();
        }
        public void Remove(Track track)
        {
            if(!tracks.Contains(track)) return;
            if(current==track.id)
            {
                Send("stop","");
                current=tracks.Count==1?"":mode==2?order[(order.IndexOf(current)+1)%order.Count]:tracks[(Index+1)%tracks.Count].id;
                failed=playing=false;
                deferred=paused=true;
                position=duration=0;
            }
            tracks.Remove(track);
            order.Remove(track.id);
            failed=false;
            Send("remove",track.id);
            Sync();
            changed?.Invoke();
        }
        void Add(Track[] items)
        {
            var known=new HashSet<string>(FileNames);
            foreach(var track in tracks) known.Add(track.id);
            int cursor=mode==2 ? order.IndexOf(current)+1 : 0;
            int previous=tracks.Count;
            foreach(var t in items)
            {
                if(string.IsNullOrEmpty(t.id) || !known.Add(t.id)) continue;
                if(tracks.Count==0) current=t.id;
                tracks.Add(t);
                if(mode==2)
                {
                    int slot=random.Next(cursor,order.Count+1);
                    order.Add(t.id);
                    (order[slot],order[order.Count-1])=(order[order.Count-1],order[slot]);
                    if(tracks.Count==1) cursor=1;
                }
            }
            if(previous==tracks.Count) return;
            Sync();
            changed?.Invoke();
        }

#if (UNITY_ANDROID || UNITY_WEBGL) && !UNITY_EDITOR
        float nextPoll;
        public void Tick()
        {
            if(Time.unscaledTime<nextPoll) return;
            nextPoll=Time.unscaledTime+.12f;
            MonitorCurrent();
            string json=Poll();
            if(string.IsNullOrEmpty(json)) return;
            var state=JsonUtility.FromJson<State>(json);
            if(state.checkedFiles)
            {
                FinishCheck(new HashSet<string>(state.missing??Array.Empty<string>(),FileNames));
                return;
            }
            if(mode==2 && state.order!=null && ValidOrder(state.order))
                order=new List<string>(state.order);
            if(state.added!=null && state.added.Length>0) Add(state.added);
            if(!string.IsNullOrEmpty(state.id) && state.id!=current && !tracks.Exists(t=>t.id==state.id)) return;
            if(deferred) return;
            if(state.playbackError)
            {
                if(state.id==current || (playing && !failed && tracks.Exists(t=>t.id==state.id)))
                {
                    current=state.id;
                    PlaybackFailed();
                }
                return;
            }
            if(failed && rejected.Contains(current) && !state.playing) return;
            failed=state.error;
            bool transition=playing!=state.playing || current!=state.id;
            playing=state.playing;
            paused=!playing && !failed;
            if(state.duration>0)
            {
                duration=state.duration;
                position=Mathf.Clamp(state.position,0,duration);
            }
            else if(paused) position=0;
            if(!string.IsNullOrEmpty(state.id) && state.id!=current && tracks.Exists(t=>t.id==state.id))
            {
                current=state.id;
            }
            if(playing && state.position>0) Played();
            if(transition || state.order!=null) Save();
        }
        public void Import(bool album=false) => Send(album?"album":"pick","");
#if UNITY_ANDROID
        AndroidJavaClass bridge;
        void Init(QuarryGame game)
        {
            bridge=new AndroidJavaClass("com.quarry.music.PlayerService");
            using var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=unity.GetStatic<AndroidJavaObject>("currentActivity");
            bridge.CallStatic("init",activity);
        }
        void Send(string action,string data) => bridge.CallStatic("send",action,data);
        string Poll() => bridge.CallStatic<string>("poll");
        internal void SaveProgress() => Send("checkpoint","");
        public void Dispose() { Send("quit",""); bridge.Dispose(); }
#else
        [DllImport("__Internal",EntryPoint="QuarryMusicSend")] static extern void Send(string action,string data);
        [DllImport("__Internal",EntryPoint="QuarryMusicPoll")] static extern string Poll();
        [DllImport("__Internal")] static extern string QuarryMusicProgress();
        void Init(QuarryGame game) => Send("init","");
        public void Dispose() => Send("quit","");
#endif
#else
        // Only enumerate metadata. Do not open, hash or decode any audio during import.
        static List<Track> Album(string root,System.Threading.CancellationToken token)
        {
            var pending=new Stack<string>();
            var result=new List<Track>();
            pending.Push(root);
            while(pending.Count>0)
            {
                token.ThrowIfCancellationRequested();
                var folder=new DirectoryInfo(pending.Pop());
                try
                {
                    foreach(var entry in folder.EnumerateFileSystemInfos())
                    {
                        token.ThrowIfCancellationRequested();
                        if((entry.Attributes & FileAttributes.ReparsePoint)!=0) continue;
                        if(entry is DirectoryInfo) { pending.Push(entry.FullName); continue; }
                        switch(entry.Extension.ToLowerInvariant())
                        {
                            case ".mp3": case ".wav": case ".ogg":
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
                            case ".m4a": case ".aac": case ".flac": case ".wma":
#endif
                                result.Add(new Track{id=entry.FullName,title=entry.Name});
                                break;
                        }
                    }
                }
                catch(Exception ex) when(ex is IOException || ex is UnauthorizedAccessException) { continue; }
            }
            result.Sort((a,b)=>FileNames.Compare(a.id,b.id));
            return result;
        }
        readonly System.Threading.CancellationTokenSource lifetime=new System.Threading.CancellationTokenSource();

        QuarryGame owner;
        AudioSource source;
        UnityWebRequest loading;
        AudioClip external;
        bool started;
        void Init(QuarryGame game)
        {
            owner=game;
            source=game.gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
        }
        public void Tick()
        {
            MonitorCurrent();
#if UNITY_STANDALONE && !UNITY_EDITOR
            if(playing && started && Time.unscaledTime>=nextProgress) SaveProgress();
#endif
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            if(native)
            {
                if(!playing || (started && Time.unscaledTime<nextCheck)) return;
                nextCheck=Time.unscaledTime+.08f;
                int state=BoxState(out float elapsed,out float length);
                if(state<0) { Stop(); PlaybackFailed(); return; }
                if(state==0) return;
                if(state==1)
                {
                    duration=length;
                    if(!started)
                    {
                        started=true;
                        if(position>0) Seek(position/Mathf.Max(.01f,length));
                        BoxControl(Control.Play,0);
                    }
                    else { position=elapsed; if(elapsed>0) Played(); }
                    return;
                }
                if(mode==1) Play(Index); else Step(1);
                return;
            }
#endif
            if(!started || !playing || AudioListener.pause) return;
            if(source.clip && source.clip.loadState==AudioDataLoadState.Failed) { Stop(); PlaybackFailed(); return; }
            if(source.isPlaying) { position=source.time; if(position>0) Played(); return; }
            if(position<=0 && source.time<=0) { Stop(); PlaybackFailed(); return; }
            if(mode==1) Play(Index);
            else Step(1);
        }
        void Stop()
        {
            playing=started=false;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            if(native) { BoxControl(Control.Close,0); native=false; }
#endif
            if(loading!=null) { loading.Abort(); loading=null; }
            source.Stop();
            source.clip=null;
            if(external) UnityEngine.Object.Destroy(external);
        }
        public void Dispose() { lifetime.Cancel(); Stop(); UnityEngine.Object.Destroy(source); }
        void Send(string action,string data)
        {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            if(native)
            {
                switch(action)
                {
                    case "volume": BoxControl(Control.Volume,Gain); return;
                    case "seek": if(started) BoxControl(Control.Seek,position); return;
                    case "pause": if(started) BoxControl(Control.Pause,0); return;
                    case "resume": if(started) BoxControl(Control.Play,0); return;
                }
            }
#endif
            switch(action)
            {
                case "volume": source.volume=Gain; break;
                case "seek":
                    if(started) source.time=position;
                    break;
                case "restore": data=current; goto case "play";
                case "stop": Stop(); break;
                case "pause":
                    if(started) { position=source.time; source.Pause(); playing=false; }
                    else { Stop(); deferred=true; }
                    break;
                case "resume":
                    if(started) { source.UnPause(); playing=true; break; }
                    goto case "play";
                case "play":
                    Stop();
                    playing=true;
                    failed=false;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
                    switch(Path.GetExtension(data).ToLowerInvariant())
                    {
                        case ".flac": case ".m4a": case ".aac": case ".wma": case ".mp3": case ".wav":
                            nextCheck=0;
                            native=playing=BoxOpen(Path.GetFullPath(data),Gain)!=0;
                            if(!native) PlaybackFailed();
                            return;
                    }
#endif
                    if(File.Exists(data)) owner.StartCoroutine(LoadFile(data));
                    else StartClip(null);
                    break;
            }
        }
        void StartClip(AudioClip clip)
        {
            if(!clip || clip.loadState==AudioDataLoadState.Failed) { PlaybackFailed(); return; }
            started=playing=true;
            source.clip=clip;
            duration=clip.length;
            position=Mathf.Clamp(position,0,Mathf.Max(0,duration-.05f));
            source.time=position;
            source.Play();
        }
        System.Collections.IEnumerator LoadFile(string path)
        {
            var type=Path.GetExtension(path).ToLowerInvariant() switch {
                ".ogg"=>AudioType.OGGVORBIS, ".wav"=>AudioType.WAV, _=>AudioType.MPEG };
            using var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,type);
            ((DownloadHandlerAudioClip)request.downloadHandler).streamAudio=true;
            loading=request;
            yield return request.SendWebRequest();
            if(loading!=request) yield break;
            loading=null;
            try { external=request.result==UnityWebRequest.Result.Success?DownloadHandlerAudioClip.GetContent(request):null; }
            catch(Exception ex) { Debug.LogWarning(ex.Message); external=null; }
            StartClip(external);
        }
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
#if UNITY_EDITOR_WIN
        // The native player outlives Play Mode. Keep the saved pause and resume state intact.
        internal void CloseEditorPlayback()
        {
            if(!native) return;
            if(started && BoxState(out float elapsed,out _)==1 && elapsed>0)
                position=elapsed;
            BoxControl(Control.Close,0);
            native=false;
        }
#endif
        bool native,picking;
        internal bool PickingMusic => picking && !ImagePickerBusy;
        float nextCheck;
        enum Control { Close, Play, Pause, Seek, Volume }
        [DllImport("QuarryPlayback",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int BoxOpen(string path,float gain);
        [DllImport("QuarryPlayback")] static extern int BoxState(out float elapsed,out float length);
        [DllImport("QuarryPlayback")] static extern void BoxControl(Control action,float value);

        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct Dialog
        {
            public int size;
            public IntPtr owner,instance;
            public string filter;
            public IntPtr custom;
            public int customMax,filterIndex;
            public IntPtr file;
            public int max;
            public IntPtr title;
            public int titleMax;
            public IntPtr directory,caption;
            public int flags;
            public short offset,extension;
            public IntPtr ext,data,hook,template,reserved;
            public int reserved2,flagsEx;
        }
        [DllImport("comdlg32.dll",CharSet=CharSet.Unicode)]
        static extern bool GetOpenFileNameW(ref Dialog dialog);
        [DllImport("ole32.dll")] static extern int OleInitialize(IntPtr reserved);
        [DllImport("ole32.dll")] static extern void OleUninitialize();
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        internal int imagePickerClosed=-2;
        internal bool ImagePickerBusy { get; private set; }

        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct FolderDialog
        {
            public IntPtr owner,root,display;
            public string title;
            public uint flags;
            public IntPtr callback,data;
            public int image;
        }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern IntPtr SHBrowseForFolderW(ref FolderDialog dialog);
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern bool SHGetPathFromIDListW(IntPtr item,System.Text.StringBuilder path);
        static List<Track> PickAlbum(System.Threading.CancellationToken token)
        {
            var dialog=new FolderDialog{title="选择文件夹（包含子文件夹）",flags=0x51};
            var item=SHBrowseForFolderW(ref dialog);
            if(item==IntPtr.Zero) return null;
            try
            {
                var path=new System.Text.StringBuilder(260);
                return SHGetPathFromIDListW(item,path)?Album(path.ToString(),token):null;
            }
            finally { Marshal.FreeCoTaskMem(item); }
        }

        static List<Track> PickFiles(bool image,IntPtr window)
        {
            const int count=65536;
            var buffer=Marshal.AllocHGlobal(count*2);
            try
            {
                Marshal.Copy(new char[count],0,buffer,count);
                var dlg=new Dialog { size=Marshal.SizeOf<Dialog>(),owner=window,
                    filter=image?"Images (*.png;*.jpg;*.jpeg)\0*.png;*.jpg;*.jpeg\0\0":"Music (*.mp3;*.wav;*.ogg;*.m4a;*.flac;*.aac;*.wma)\0*.mp3;*.wav;*.ogg;*.m4a;*.flac;*.aac;*.wma\0\0",file=buffer,max=count,
                    flags=0x80000|0x1000|(image?0:0x200)|8 };
                if(!GetOpenFileNameW(ref dlg)) return null;
                var paths=Marshal.PtrToStringUni(buffer,count).Split('\0');
                var items=new List<Track>();
                for(int i=paths[1]==""?0:1;i<paths.Length && paths[i]!="";i++)
                {
                    string path=i==0?paths[0]:Path.Combine(paths[0],paths[i]);
                    items.Add(new Track{id=path,title=Path.GetFileName(path)});
                }
                return items;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        internal async void PickWindows(Action<string> image=null,bool album=false)
        {
            if(picking) return;
            picking=true;
            ImagePickerBusy=image!=null;
            try
            {
                // Capture the parent on Unity's thread, before starting the STA picker.
                var window=image!=null?GetActiveWindow():IntPtr.Zero;
                var result=new System.Threading.Tasks.TaskCompletionSource<List<Track>>();
                var thread=new System.Threading.Thread(()=>{
                    int hr=OleInitialize(IntPtr.Zero);
                    try
                    {
                        if(hr<0) Marshal.ThrowExceptionForHR(hr);
                        result.SetResult(album?PickAlbum(lifetime.Token):PickFiles(image!=null,window));
                    }
                    catch(Exception e) { result.SetException(e); }
                    finally { if(hr>=0) OleUninitialize(); }
                }) { IsBackground=true };
                // OleInitialize requires STA; Unity's default worker is MTA.
                thread.SetApartmentState(System.Threading.ApartmentState.STA);
                thread.Start();
                var items=await result.Task;
                if(!owner || items==null || items.Count==0) return;
                if(image!=null) image(items[0].id);
                else if(source && !lifetime.IsCancellationRequested) Add(items.ToArray());
            }
            catch(OperationCanceledException) { }
            catch(Exception e) { failed=true; Debug.LogException(e); }
            finally
            {
                if(ImagePickerBusy && owner) imagePickerClosed=Time.frameCount;
                ImagePickerBusy=picking=false;
            }
        }
#endif
#if UNITY_EDITOR && !UNITY_EDITOR_WIN
        async void PickEditorAlbum()
        {
            var folder=UnityEditor.EditorUtility.OpenFolderPanel("选择文件夹","","");
            if(folder=="") return;
            try
            {
                var items=await System.Threading.Tasks.Task.Run(()=>Album(folder,lifetime.Token));
                if(source) Add(items.ToArray());
            }
            catch(OperationCanceledException) { }
        }
#endif
        public void Import(bool album=false)
        {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            PickWindows(album:album);
#elif UNITY_EDITOR
            if(album) { PickEditorAlbum(); return; }
            var path=UnityEditor.EditorUtility.OpenFilePanel("音乐盒","","mp3,wav,ogg");
            if(path!="") Add(new[]{new Track{id=path,title=Path.GetFileName(path)}});
#else
            failed=true;
#endif
        }
#endif
    }
}
