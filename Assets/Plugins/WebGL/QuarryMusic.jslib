mergeInto(LibraryManager.library, {
    QuarryMusicSend: function(actionPtr, dataPtr) {
        var action=UTF8ToString(actionPtr), data=UTF8ToString(dataPtr);
        if(action==="init") {
            var audio=new Audio(), session=navigator.mediaSession;
            var queue=[], order=[], shuffled=false, mode=0, id="", url="", serial=0, failed=false;
            var files=new Map(), added=[], dirty=false, db;
            var open=new Promise(function(resolve) {
                try {
                    var request=indexedDB.open("QuarryMusic",1);
                    request.onupgradeneeded=function(){request.result.createObjectStore("tracks");};
                    request.onsuccess=function(){ db=request.result; resolve(); };
                    request.onerror=request.onblocked=function(){resolve();};
                } catch(e) { resolve(); }
            });
            function store(key,file) {
                return open.then(function(){
                    if(!db) return;
                    return new Promise(function(resolve) {
                        try {
                            var tx=db.transaction("tracks","readwrite");
                            tx.oncomplete=tx.onabort=resolve;
                            var table=tx.objectStore("tracks");
                            if(file) table.put(file,key);
                            else table.delete(key);
                        } catch(e) { resolve(); }
                    });
                });
            }
            function read(key) {
                if(files.has(key)) return Promise.resolve(files.get(key));
                return open.then(function(){
                    if(!db) return null;
                    return new Promise(function(resolve,reject){
                        var r=db.transaction("tracks").objectStore("tracks").get(key);
                        r.onsuccess=function(){resolve(r.result);};
                        r.onerror=reject;
                    });
                });
            }
            function notify() {
                dirty=true;
                if(session) session.playbackState=audio.paused?"paused":"playing";
            }
            var pending=0, blocked=false;
            var progressKey="Quarry.Music.v1:"+location.pathname, lastSave=0;
            function checkpoint() {
                if(!url || failed || blocked || audio.ended || !Number.isFinite(audio.duration) || !audio.duration) return;
                try {
                    localStorage.setItem(progressKey,JSON.stringify({id:id,playing:!audio.paused,
                        position:pending||audio.currentTime,duration:audio.duration}));
                    lastSave=Date.now();
                } catch(e) {}
            }
            audio.ontimeupdate=function(){if(!audio.paused && Date.now()-lastSave>=10000) checkpoint();};
            window.addEventListener("pagehide",checkpoint);
            document.addEventListener("visibilitychange",checkpoint);
            function unlock() {
                if(blocked) { blocked=false; start(serial); }
            }
            document.addEventListener("pointerup",unlock,true);
            document.addEventListener("keydown",unlock,true);
            function seek(seconds) {
                pending=seconds;
                if(audio.readyState && Number.isFinite(audio.duration)) {
                    audio.currentTime=Math.min(seconds,Math.max(0,audio.duration-.05));
                    pending=0;
                }
                notify();
            }
            audio.onloadedmetadata=function(){if(pending>0) seek(pending); notify();};
            audio.onseeked=function(){notify(); checkpoint();};
            function stop() {
                blocked=false;
                pending=0;
                serial++;
                audio.pause();
                audio.removeAttribute("src");
                audio.load();
                if(url) URL.revokeObjectURL(url);
                url="";
                notify();
            }
            function error() { failed=true; notify(); }
            function start(token) {
                var p=audio.play();
                if(p) p.catch(function(e){if(token!==serial || e.name==="AbortError") return;
                    if(e.name==="NotAllowedError") { blocked=true; notify(); }
                    else error();});
            }
            function play(key,offset) {
                stop();
                pending=offset||0;
                id=key;
                failed=false;
                var token=serial;
                var track=queue.find(function(t){return t.id===key;});
                if(session && track && typeof MediaMetadata!=="undefined")
                    session.metadata=new MediaMetadata({title:track.title,artist:"音乐盒"});
                read(key).then(function(item){
                    return item && item.kind==="file" ? item.getFile() : item;
                }).then(function(blob){
                    if(token!==serial) return;
                    if(!blob) { error(); return; }
                    audio.src=url=URL.createObjectURL(blob);
                    start(token);
                }).catch(function(){if(token===serial) error();});
            }
            function step(by) {
                var n=queue.length, i=queue.findIndex(function(t){return t.id===id;});
                if(!n) return;
                if(mode!==2) { play(queue[(i+by+n)%n].id); return; }
                var next=order.indexOf(id)+by;
                if(next>=n) {
                    for(var k=n-1;k>0;k--) {
                        var j=Math.floor(Math.random()*(k+1)), tmp=order[k];
                        order[k]=order[j];
                        order[j]=tmp;
                    }
                    if(n>1 && order[0]===id) { order[0]=order[1]; order[1]=id; }
                    shuffled=true;
                    next=0;
                }
                play(order[(next+n)%n]);
            }
            function resume() {
                if(audio.getAttribute("src") && !audio.ended && !failed) start(serial);
                else play(id);
            }
            function pause() { blocked=false; serial++; audio.pause(); notify(); }
            audio.onpause=audio.onplaying=function(){notify(); checkpoint();};
            audio.onerror=error;
            audio.onended=function(){
                if(!queue.length) return;
                step(mode===1?0:1);
            };
            if(session) {
                var actions={play:resume,pause:pause,previoustrack:function(){step(-1);},
                    nexttrack:function(){step(1);},stop:stop};
                Object.keys(actions).forEach(function(k){
                    try { session.setActionHandler(k,actions[k]); } catch(e) {}
                });
            }
            var checked=null;
            async function checkFiles(snapshot) {
                var missing=[];
                for(var i=0;i<snapshot.length;i++) {
                    var key=snapshot[i].id;
                    try {
                        var item=await read(key);
                        if(!item && db) missing.push(key);
                        else if(item && item.kind==="file") await item.getFile();
                    } catch(e) {
                        if(e.name==="NotFoundError") missing.push(key);
                    }
                    if((i+1)%64===0) await new Promise(function(done){setTimeout(done,0);});
                }
                checked=missing;
            }
            function pick(album) {
                var selected=[];
                function accept(item,path) {
                    if(!/\.(mp3|ogg|wav|flac|m4a|aac|opus)$/i.test(item.name)) return;
                    var key=path+":"+item.size+":"+item.lastModified;
                    files.set(key,item);
                    selected.push({id:key,title:item.name});
                }
                function finish() {
                    added=added.concat(selected);
                    failed=false;
                    notify();
                }
                function fallback() {
                    var input=document.createElement("input");
                    input.type="file";
                    input.multiple=true;
                    input.accept="audio/*,.mp3,.wav,.ogg,.m4a,.flac,.aac,.opus";
                    if(album) input.webkitdirectory=true;
                    input.onchange=function(){
                        for(var i=0;i<input.files.length;i++) {
                            var file=input.files[i];
                            accept(file,file.webkitRelativePath||file.name);
                        }
                        finish();
                    };
                    input.click();
                }
                // Persist handles, never blobs. Legacy browsers keep File references for this session.
                async function handle(item,path) {
                    if(item.kind==="directory") {
                        for await(var child of item.values()) await handle(child,path+"/"+child.name);
                    } else if(/\.(mp3|ogg|wav|flac|m4a|aac|opus)$/i.test(item.name)) {
                        var file=await item.getFile();
                        accept(file,path);
                        var key=selected[selected.length-1].id;
                        files.set(key,item);
                        await store(key,item);
                    }
                }
                if(album?!window.showDirectoryPicker:!window.showOpenFilePicker) { fallback(); return; }
                (async function(){
                    var items=album?[await window.showDirectoryPicker()]:await window.showOpenFilePicker({multiple:true});
                    for(var i=0;i<items.length;i++) await handle(items[i],items[i].name);
                    finish();
                })().catch(function(e){
                    if(e.name==="AbortError") return;
                    if(!selected.length) fallback(); else finish();
                });
            }
            Module["quarryMusic"]={
                send:function(cmd,arg) {
                    switch(cmd) {
                        case "queue":
                            var q=JSON.parse(arg);
                            queue=q.tracks; mode=q.mode; order=q.order||[];
                            if(!audio.getAttribute("src") && !url) id=q.current;
                            break;
                        case "volume": audio.volume=Number(arg); audio.muted=Number(arg)===0; break;
                        case "pick": pick(false); break;
                        case "album": pick(true); break;
                        case "check": checkFiles(arg?[{id:arg}]:queue.slice()); break;
                        case "remove": files.delete(arg); store(arg,null); break;
                        case "restore":
                            var state=JSON.parse(arg);
                            play(state.id,state.position);
                            break;
                        case "seek": seek(Number(arg)); break;
                        case "play": play(arg); break;
                        case "resume": if(arg===id) resume(); else play(arg); break;
                        case "pause": pause(); break;
                        case "stop":
                            stop();
                            try { localStorage.removeItem(progressKey); } catch(e) {}
                            break;
                        case "quit":
                            checkpoint();
                            window.removeEventListener("pagehide",checkpoint);
                            document.removeEventListener("visibilitychange",checkpoint);
                            document.removeEventListener("pointerup",unlock,true);
                            document.removeEventListener("keydown",unlock,true);
                            stop();
                            if(session) Object.keys(actions).forEach(function(k){
                                try { session.setActionHandler(k,null); } catch(e) {}
                            });
                            if(db) db.close();
                            delete Module["quarryMusic"];
                            break;
                    }
                },
                poll:function() {
                    if(checked!==null) {
                        var result=JSON.stringify({checkedFiles:true,missing:checked});
                        checked=null;
                        var size=lengthBytesUTF8(result)+1, out=_malloc(size);
                        stringToUTF8(result,out,size);
                        return out;
                    }
                    if(!dirty && audio.paused) return 0;
                    dirty=false;
                    var json=JSON.stringify({id:id,playing:blocked || (!audio.paused && !audio.ended),position:audio.ended?0:(pending||audio.currentTime),duration:Number.isFinite(audio.duration)?audio.duration:0,error:failed,playbackError:failed,added:added.splice(0),order:shuffled?order:undefined});
                    shuffled=false;
                    var n=lengthBytesUTF8(json)+1, ptr=_malloc(n);
                    stringToUTF8(json,ptr,n);
                    return ptr;
                }
            };
        } else Module["quarryMusic"].send(action,data);
    },
    QuarryMusicProgress: function() {
        try {
            var json=localStorage.getItem("Quarry.Music.v1:"+location.pathname);
            if(!json) return 0;
            var n=lengthBytesUTF8(json)+1, ptr=_malloc(n);
            stringToUTF8(json,ptr,n);
            return ptr;
        } catch(e) { return 0; }
    },
    QuarryMusicPoll: function() {
        return Module["quarryMusic"].poll();
    }
});
