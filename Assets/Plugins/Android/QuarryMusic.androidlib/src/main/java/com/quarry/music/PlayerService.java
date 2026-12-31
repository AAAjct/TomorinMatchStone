package com.quarry.music;

import android.app.*;
import android.content.*;
import android.media.*;
import android.media.session.*;
import android.net.Uri;
import android.os.*;
import org.json.*;
import java.lang.ref.WeakReference;
import java.util.ArrayList;
import java.util.Collections;
import java.util.concurrent.ConcurrentLinkedQueue;

public class PlayerService extends Service {
    private static final Handler main=new Handler(Looper.getMainLooper());
    private static final ConcurrentLinkedQueue<String> events=new ConcurrentLinkedQueue<>();
    private static WeakReference<Activity> host;
    private static PlayerService service;
    private static JSONArray tracks;
    private static int mode;
    private static final ArrayList<String> order=new ArrayList<>();
    private static boolean shuffled;
    private static float volume;
    private static String current="";
    private static boolean playing;
    private MediaSession session;
    private MediaPlayer player;
    private AudioManager audio;
    private AudioFocusRequest focus;
    private boolean ready, resumeOnGain;
    private static long seekMs;
    private static final String channel="quarry_music";

    public static void init(Activity a) { host=new WeakReference<>(a); }

    public static String poll() {
        // Unity polls from a different thread. Only query MediaPlayer on the service looper.
        main.post(()->{
            if(service!=null && service.ready && playing && events.isEmpty()) report(null,false);
        });
        return events.poll();
    }
    private void seek(long ms) {
        seekMs=ms;
        if(!ready) return;
        player.seekTo(Math.min(ms,Math.max(0,player.getDuration()-50)),MediaPlayer.SEEK_CLOSEST);
        seekMs=0;
    }

    static void report(JSONArray added,boolean error) {
        if(Looper.myLooper()!=Looper.getMainLooper()) {
            main.post(()->report(added,error));
            return;
        }
        try {
            MediaPlayer active=service!=null && service.ready?service.player:null;
            events.add(new JSONObject().put("id",current).put("playing",playing)
                .put("duration",active==null?0:active.getDuration()/1000.0)
                .put("position",active==null?0:active.getCurrentPosition()/1000.0)
                .put("order",shuffled?new JSONArray(order):null)
                .put("added",added).put("error",error).toString());
            shuffled=false;
        } catch(JSONException ignored) {}
    }

    private static void checkFiles(Context app,JSONArray snapshot) {
        new Thread(()->{
            android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_BACKGROUND);
            JSONArray missing=new JSONArray();
            for(int i=0;snapshot!=null && i<snapshot.length();i++) {
                JSONObject track=snapshot.optJSONObject(i);
                if(track==null) continue;
                String id=track.optString("id","");
                Uri uri=Uri.parse(id);
                try {
                    if("content".equals(uri.getScheme())) {
                        // Query metadata only. A permission error or unavailable provider is not a deletion.
                        try(android.database.Cursor rows=app.getContentResolver().query(uri,
                                new String[]{android.provider.OpenableColumns.DISPLAY_NAME},null,null,null)) {
                            if(rows!=null && !rows.moveToFirst() && !rows.getExtras().getBoolean(android.provider.DocumentsContract.EXTRA_LOADING))
                                missing.put(id);
                        }
                    } else if("file".equals(uri.getScheme()) || uri.getScheme()==null) {
                        java.nio.file.Path path=java.nio.file.Paths.get(uri.getPath());
                        if(java.nio.file.Files.notExists(path) || java.nio.file.Files.isDirectory(path)) missing.put(id);
                    }
                } catch(RuntimeException ignored) { }
            }
            events.add("{\"checkedFiles\":true,\"missing\":"+missing+"}");
        },"QuarryCheck").start();
    }

    public static void send(String action,String data) {
        main.post(()->{
            Activity a=host.get();
            if(a==null) return;
            try {
                switch(action) {
                    case "seek":
                        if(service!=null) service.seek(Math.round(Double.parseDouble(data)*1000));
                        break;
                    case "restore":
                        JSONObject state=new JSONObject(data);
                        seekMs=Math.round(state.getDouble("position")*1000);
                        String key=state.getString("id");
                        if(service!=null) service.command("restore",key);
                        else a.startForegroundService(new Intent(a,PlayerService.class).setAction("restore").putExtra("id",key));
                        break;
                    case "pick": Picker.choose(a,false); break;
                    case "album": Picker.choose(a,true); break;
                    case "check":
                        checkFiles(a.getApplicationContext(),data.isEmpty()?tracks:
                            new JSONArray().put(new JSONObject().put("id",data)));
                        break;
                    case "queue":
                        JSONObject q=new JSONObject(data);
                        tracks=q.getJSONArray("tracks");
                        mode=q.getInt("mode");
                        order.clear();
                        if(mode==2) {
                            JSONArray ids=q.getJSONArray("order");
                            for(int i=0;i<ids.length();i++) order.add(ids.getString(i));
                        }
                        if(service==null || service.player==null) current=q.getString("current");
                        break;
                    case "remove":
                        if(data.startsWith("content:") && !android.provider.DocumentsContract.isTreeUri(Uri.parse(data))) a.getContentResolver().releasePersistableUriPermission(Uri.parse(data),Intent.FLAG_GRANT_READ_URI_PERMISSION);
                        break;
                    case "volume":
                        volume=Float.parseFloat(data);
                        if(service!=null && service.player!=null) service.player.setVolume(volume,volume);
                        break;
                    case "stop": case "quit":
                        if(service!=null) service.end(false);
                        break;
                    default:
                        if(service!=null) service.command(action,data);
                        else if(!action.equals("pause"))
                            a.startForegroundService(new Intent(a,PlayerService.class).setAction(action).putExtra("id",data));
                }
            } catch(Exception e) { android.util.Log.e("QuarryMusic",action,e); report(null,true); }
        });
    }

    @Override public IBinder onBind(Intent intent) { return null; }
    @Override public void onCreate() {
        super.onCreate();
        service=this;
        getSystemService(NotificationManager.class).createNotificationChannel(
            new NotificationChannel(channel,"音乐盒",NotificationManager.IMPORTANCE_LOW));
        session=new MediaSession(this,"Quarry");
        session.setCallback(new MediaSession.Callback(){
            public void onPlay() { command("resume",current); }
            public void onPause() { pause(); }
            public void onSkipToNext() { step(1); }
            public void onSkipToPrevious() { step(-1); }
            public void onSeekTo(long ms) { if(ready) seek(ms); }
            public void onStop() { end(false); }
        });
        session.setActive(true);
        audio=getSystemService(AudioManager.class);
        focus=new AudioFocusRequest.Builder(AudioManager.AUDIOFOCUS_GAIN)
            .setAudioAttributes(attributes()).setOnAudioFocusChangeListener(change->{
                if(change==AudioManager.AUDIOFOCUS_GAIN) {
                    if(resumeOnGain) command("resume",current);
                } else {
                    boolean active=playing;
                    pause();
                    resumeOnGain=active && change!=AudioManager.AUDIOFOCUS_LOSS;
                }
            }).build();
    }

    private AudioAttributes attributes() {
        return new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA)
            .setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build();
    }

    @Override public int onStartCommand(Intent intent,int flags,int startId) {
        if(intent==null || tracks==null || tracks.length()==0) {
            stopSelf(startId);
            return START_NOT_STICKY;
        }
        command(intent.getAction(),intent.getStringExtra("id"));
        return START_NOT_STICKY;
    }

    private int index() {
        for(int i=0;i<tracks.length();i++)
            if(tracks.optJSONObject(i).optString("id").equals(current)) return i;
        return 0;
    }
    private void step(int by) {
        int n=tracks.length();
        if(n==0) return;
        if(mode!=2) {
            command("play",tracks.optJSONObject((index()+by+n)%n).optString("id"));
            return;
        }
        int next=order.indexOf(current)+by;
        if(next>=n) {
            Collections.shuffle(order);
            if(n>1 && order.get(0).equals(current)) Collections.swap(order,0,1);
            shuffled=true;
            next=0;
        }
        command("play",order.get((next+n)%n));
    }

    private void command(String action,String id) {
        switch(action) {
            case "prev": step(-1); return;
            case "next": step(1); return;
            case "pause": pause(); return;
        }
        try {
            resumeOnGain=false;
            if("play".equals(action)) seekMs=0;
            boolean reuse="resume".equals(action) && player!=null && current.equals(id);
            if(!reuse) release();
            current=id;
            playing=true;
            publish();
            if(audio.requestAudioFocus(focus)!=AudioManager.AUDIOFOCUS_REQUEST_GRANTED) { end(false); return; }
            if(reuse) { if(ready) player.start(); requestNotifications(); return; }
            player=new MediaPlayer();
            player.setAudioAttributes(attributes());
            player.setWakeMode(this,PowerManager.PARTIAL_WAKE_LOCK);
            player.setVolume(volume,volume);
            player.setOnPreparedListener(p->{
                if(p!=player) return;
                ready=true;
                if(seekMs>0) seek(seekMs);
                if(playing) p.start();
                publish();
                if(playing) requestNotifications();
            });
            player.setOnSeekCompleteListener(p->{ if(p==player && ready) publish(); });
            player.setOnCompletionListener(p->{
                if(p!=player) return;
                step(mode==1?0:1);
            });
            player.setOnErrorListener((p,what,extra)->{ if(p==player) end(true); return true; });
            player.setDataSource(this,Uri.parse(current));
            player.prepareAsync();
        } catch(Exception e) { android.util.Log.e("QuarryMusic","Playback failed",e); end(true); }
    }

    private void requestNotifications() {
        Activity a=host==null?null:host.get();
        if(Build.VERSION.SDK_INT<33 || a==null || a.isFinishing() || !a.hasWindowFocus()) return;
        String permission="android.permission.POST_NOTIFICATIONS";
        SharedPreferences prefs=getSharedPreferences("quarry_music",MODE_PRIVATE);
        if(a.checkSelfPermission(permission)==android.content.pm.PackageManager.PERMISSION_GRANTED ||
                prefs.getBoolean("asked",false)) return;
        prefs.edit().putBoolean("asked",true).apply();
        a.requestPermissions(new String[]{permission},518);
    }

    private void pause() {
        resumeOnGain=false;
        if(!playing) return;
        playing=false;
        if(ready) player.pause();
        publish();
    }

    private Notification.Action button(String command,int icon,String text) {
        Intent intent=new Intent(this,PlayerService.class).setAction(command).putExtra("id",current);
        PendingIntent pi=PendingIntent.getService(this,0,intent,PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
        return new Notification.Action.Builder(icon,text,pi).build();
    }

    private void publish() {
        String title=tracks.optJSONObject(index()).optString("title");
        MediaMetadata.Builder metadata=new MediaMetadata.Builder()
            .putString(MediaMetadata.METADATA_KEY_TITLE,title)
            .putString(MediaMetadata.METADATA_KEY_ARTIST,"音乐盒");
        long actions=PlaybackState.ACTION_PLAY|PlaybackState.ACTION_PAUSE|PlaybackState.ACTION_PLAY_PAUSE|
            PlaybackState.ACTION_SKIP_TO_NEXT|PlaybackState.ACTION_SKIP_TO_PREVIOUS|PlaybackState.ACTION_STOP;
        if(ready) {
            metadata.putLong(MediaMetadata.METADATA_KEY_DURATION,player.getDuration());
            actions|=PlaybackState.ACTION_SEEK_TO;
        }
        session.setMetadata(metadata.build());
        int state=!playing?PlaybackState.STATE_PAUSED:ready?PlaybackState.STATE_PLAYING:PlaybackState.STATE_BUFFERING;
        session.setPlaybackState(new PlaybackState.Builder().setActions(actions)
            .setState(state,ready?player.getCurrentPosition():0,playing && ready?1f:0f).build());
        Notification.Builder b=new Notification.Builder(this,channel)
            .setSmallIcon(android.R.drawable.ic_media_play).setContentTitle(title).setContentText("音乐盒")
            .setVisibility(Notification.VISIBILITY_PUBLIC).setOnlyAlertOnce(true).setOngoing(playing)
            .setStyle(new Notification.MediaStyle().setMediaSession(session.getSessionToken()).setShowActionsInCompactView(0,1,2))
            .addAction(button("prev",android.R.drawable.ic_media_previous,"上一首"))
            .addAction(playing?button("pause",android.R.drawable.ic_media_pause,"暂停"):
                button("resume",android.R.drawable.ic_media_play,"播放"))
            .addAction(button("next",android.R.drawable.ic_media_next,"下一首"));
        Intent launch=getPackageManager().getLaunchIntentForPackage(getPackageName());
        if(launch!=null) b.setContentIntent(PendingIntent.getActivity(this,0,launch,PendingIntent.FLAG_IMMUTABLE));
        if(Build.VERSION.SDK_INT>=31)
            b.setForegroundServiceBehavior(Notification.FOREGROUND_SERVICE_IMMEDIATE);
        if(Build.VERSION.SDK_INT>=29)
            startForeground(518,b.build(),android.content.pm.ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PLAYBACK);
        else startForeground(518,b.build());
        report(null,false);
    }

    private void release() {
        ready=false;
        if(player!=null) { player.release(); player=null; }
    }
    private void end(boolean error) {
        release();
        audio.abandonAudioFocusRequest(focus);
        playing=resumeOnGain=false;
        if(error) {
            try { events.add(new JSONObject().put("id",current).put("playbackError",true).toString()); }
            catch(JSONException ignored) {}
        } else report(null,false);
        stopForeground(STOP_FOREGROUND_REMOVE);
        stopSelf();
    }
    @Override public void onDestroy() {
        release();
        audio.abandonAudioFocusRequest(focus);
        session.setActive(false);
        session.release();
        service=null;
        playing=false;
        super.onDestroy();
    }
}
