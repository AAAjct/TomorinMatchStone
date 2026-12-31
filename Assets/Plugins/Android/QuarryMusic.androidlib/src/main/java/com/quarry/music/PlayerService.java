package com.quarry.music;

import android.app.*;
import android.content.*;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.drawable.Drawable;
import android.media.*;
import android.media.session.*;
import android.net.Uri;
import android.provider.Settings;
import android.widget.RemoteViews;
import android.os.*;
import org.json.*;
import java.lang.ref.WeakReference;
import java.util.ArrayList;
import java.util.Collections;
import java.util.concurrent.ConcurrentLinkedQueue;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.concurrent.atomic.AtomicReference;

public class PlayerService extends Service {
    private static final Handler main=new Handler(Looper.getMainLooper());
    private static final ConcurrentLinkedQueue<String> events=new ConcurrentLinkedQueue<>();
    // Progress is replaceable; imports, checks, shuffle changes and errors are not.
    private static final AtomicInteger pendingCommands=new AtomicInteger();
    private static final AtomicReference<String> snapshot=new AtomicReference<>();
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
    private Bitmap artwork;
    private String notificationTitle;
    private MediaPlayer player;
    private AudioManager audio;
    private AudioFocusRequest focus;
    private boolean ready, resumeOnGain;
    private static long seekMs;
    private static final boolean useControls="vivo".equalsIgnoreCase(Build.MANUFACTURER)
        || "vivo".equalsIgnoreCase(Build.BRAND) || "iQOO".equalsIgnoreCase(Build.BRAND)
        || "iQOO".equalsIgnoreCase(Build.MANUFACTURER);
    private static final String channel=useControls?"quarry_controls":"quarry_music";
    private long nextPermissionCheck;
    private boolean prompted, retryPermission, awaitingPermission;

    public static void init(Activity a) { host=new WeakReference<>(a); }

    public static String progress() {
        Activity a=host.get();
        return a==null?null:a.getSharedPreferences("quarry_music",MODE_PRIVATE).getString("progress",null);
    }

    // Unity can be suspended while the foreground service keeps changing tracks.
    private final Runnable checkpoint=this::saveProgress;
    private void saveProgress() {
        main.removeCallbacks(checkpoint);
        if(!ready) return;
        try {
            String json=new JSONObject().put("id",current).put("playing",playing)
                .put("duration",player.getDuration()/1000.0)
                .put("position",player.getCurrentPosition()/1000.0).toString();
            getSharedPreferences("quarry_music",MODE_PRIVATE).edit().putString("progress",json).apply();
        } catch(JSONException | IllegalStateException ignored) {}
        if(playing) main.postDelayed(checkpoint,10000);
    }

    public static String poll() {
        // Unity polls from a different thread. Only query MediaPlayer on the service looper.
        main.post(()->{
            if(service==null || !playing) return;
            if(service.retryPermission && SystemClock.elapsedRealtime()>=service.nextPermissionCheck) {
                service.nextPermissionCheck=SystemClock.elapsedRealtime()+1500;
                service.requestNotifications();
            }
            if(service.ready && events.isEmpty()) report(null,false);
        });
        if(pendingCommands.get()!=0) return null;
        String event=events.poll();
        return event!=null?event:snapshot.getAndSet(null);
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
            String state=new JSONObject().put("id",current).put("playing",playing)
                .put("duration",active==null?0:active.getDuration()/1000.0)
                .put("position",active==null?0:active.getCurrentPosition()/1000.0)
                .put("order",shuffled?new JSONArray(order):null)
                .put("added",added).put("error",error).toString();
            if(added!=null || shuffled || error) {
                snapshot.set(null);
                events.add(state);
            } else snapshot.set(state);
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
        boolean transport="pause".equals(action) || "resume".equals(action) || "play".equals(action);
        if(transport) pendingCommands.incrementAndGet();
        main.post(()->{
            if(transport) snapshot.set(null);
            Activity a=host.get();
            try {
                if(a==null) return;
                switch(action) {
                    case "checkpoint":
                        if(service!=null) service.saveProgress();
                        break;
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
                        if(data.startsWith("file:")) Picker.removeCopy(a,Uri.parse(data));
                        if(data.startsWith("content:") && !android.provider.DocumentsContract.isTreeUri(Uri.parse(data))) a.getContentResolver().releasePersistableUriPermission(Uri.parse(data),Intent.FLAG_GRANT_READ_URI_PERMISSION);
                        break;
                    case "volume":
                        volume=Float.parseFloat(data);
                        if(service!=null && service.player!=null) service.player.setVolume(volume,volume);
                        break;
                    case "stop": case "quit":
                        if(action.equals("stop"))
                            a.getSharedPreferences("quarry_music",MODE_PRIVATE).edit().remove("progress").apply();
                        else if(service!=null) service.saveProgress();
                        if(service!=null) service.end(false);
                        break;
                    default:
                        if(service!=null) service.command(action,data);
                        else if(!action.equals("pause"))
                            a.startForegroundService(new Intent(a,PlayerService.class).setAction(action).putExtra("id",data));
                }
            } catch(Exception e) { android.util.Log.e("QuarryMusic",action,e); report(null,true); }
            finally { if(transport) pendingCommands.decrementAndGet(); }
        });
    }

    @Override public IBinder onBind(Intent intent) { return null; }
    @Override public void onCreate() {
        super.onCreate();
        service=this;
        NotificationChannel music=new NotificationChannel(channel,useControls?"音乐盒播放控制":"音乐盒",
            useControls?NotificationManager.IMPORTANCE_DEFAULT:NotificationManager.IMPORTANCE_LOW);
        if(useControls) music.setSound(null,null);
        music.setLockscreenVisibility(Notification.VISIBILITY_PUBLIC);
        music.setShowBadge(false);
        getSystemService(NotificationManager.class).createNotificationChannel(music);
        session=new MediaSession(this,"Quarry");
        session.setPlaybackToLocal(attributes());
        // Use one bounded fallback image, including for adaptive launcher icons.
        Drawable icon=getApplicationInfo().loadIcon(getPackageManager()).mutate();
        artwork=Bitmap.createBitmap(256,256,Bitmap.Config.ARGB_8888);
        icon.setBounds(0,0,256,256);
        icon.draw(new Canvas(artwork));
        session.setCallback(new MediaSession.Callback(){
            public void onPlay() { command("resume",current); }
            public void onPause() { pause(); }
            public void onSkipToNext() { step(1); }
            public void onSkipToPrevious() { step(-1); }
            public void onSeekTo(long ms) { if(ready) seek(ms); }
            public void onStop() { end(false); }
        });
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
            if(awaitingPermission) prompted=awaitingPermission=false;
            if("play".equals(action)) seekMs=0;
            boolean reuse="resume".equals(action) && player!=null && current.equals(id);
            if(!reuse) release();
            current=id;
            playing=true;
            publish();
            if(audio.requestAudioFocus(focus)!=AudioManager.AUDIOFOCUS_REQUEST_GRANTED) { end(false); return; }
            if(reuse) { if(ready) player.start(); saveProgress(); requestNotifications(); return; }
            player=new MediaPlayer();
            player.setAudioAttributes(attributes());
            player.setWakeMode(this,PowerManager.PARTIAL_WAKE_LOCK);
            player.setVolume(volume,volume);
            player.setOnPreparedListener(p->{
                if(p!=player) return;
                ready=true;
                if(seekMs>0) seek(seekMs);
                else saveProgress();
                if(playing) p.start();
                publish();
                if(playing) requestNotifications();
            });
            player.setOnSeekCompleteListener(p->{ if(p==player && ready) { saveProgress(); publish(); } });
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
        retryPermission=a==null || a.isFinishing() || a.isDestroyed() || !a.hasWindowFocus();
        if(retryPermission) return;
        if(awaitingPermission) {
            retryPermission=awaitingPermission=!getSystemService(NotificationManager.class).areNotificationsEnabled();
            if(!awaitingPermission) publish();
            return;
        }
        if(prompted) return;
        NotificationManager nm=getSystemService(NotificationManager.class);
        boolean appBlocked=!nm.areNotificationsEnabled();
        if(Build.VERSION.SDK_INT>=33 && appBlocked) {
            SharedPreferences prefs=getSharedPreferences("quarry_music",MODE_PRIVATE);
            if(!prefs.getBoolean("asked",false)) {
                prompted=retryPermission=awaitingPermission=true;
                prefs.edit().putBoolean("asked",true).apply();
                a.requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},518);
                return;
            }
        }
        if(!useControls) return;
        NotificationChannel c=nm.getNotificationChannel(channel);
        if(!appBlocked && c!=null && c.getImportance()!=NotificationManager.IMPORTANCE_NONE) return;
        prompted=true;
        new AlertDialog.Builder(a)
            .setTitle(appBlocked?"游戏通知已关闭":"音乐盒播放控制通知已关闭")
            .setMessage("要在通知中心和锁屏显示播放器，请允许通知，并开启锁屏通知。")
            .setNegativeButton("暂不开启",null)
            .setPositiveButton("去设置",(dialog,which)->{
                Intent settings=new Intent(appBlocked?Settings.ACTION_APP_NOTIFICATION_SETTINGS:
                    Settings.ACTION_CHANNEL_NOTIFICATION_SETTINGS);
                settings.putExtra(Settings.EXTRA_APP_PACKAGE,getPackageName());
                if(!appBlocked) settings.putExtra(Settings.EXTRA_CHANNEL_ID,channel);
                if(settings.resolveActivity(getPackageManager())!=null) a.startActivity(settings);
                else a.startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,
                    Uri.parse("package:"+getPackageName())));
            }).show();
    }

    private void pause() {
        resumeOnGain=false;
        if(!playing) { report(null,false); return; }
        playing=false;
        if(ready) player.pause();
        saveProgress();
        publish();
    }

    private PendingIntent control(String command) {
        Intent intent=new Intent(this,PlayerService.class).setAction(command).putExtra("id",current);
        return PendingIntent.getService(this,0,intent,PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
    }

    private Notification.Action button(String command,int icon,String text) {
        return new Notification.Action.Builder(icon,text,control(command)).build();
    }

    private void publish() {
        String title=tracks.optJSONObject(index()).optString("title");
        notificationTitle=title;
        MediaMetadata.Builder metadata=new MediaMetadata.Builder()
            .putString(MediaMetadata.METADATA_KEY_MEDIA_ID,current)
            .putString(MediaMetadata.METADATA_KEY_DISPLAY_TITLE,title)
            .putString(MediaMetadata.METADATA_KEY_DISPLAY_SUBTITLE,"音乐盒")
            .putBitmap(MediaMetadata.METADATA_KEY_DISPLAY_ICON,artwork)
            .putBitmap(MediaMetadata.METADATA_KEY_ALBUM_ART,artwork)
            .putString(MediaMetadata.METADATA_KEY_ALBUM,"音乐盒")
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
        // Controllers connecting on activation should already see a title and transport actions.
        if(!session.isActive()) session.setActive(true);
        Notification notification=buildNotification();
        if(Build.VERSION.SDK_INT>=29)
            startForeground(518,notification,android.content.pm.ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PLAYBACK);
        else startForeground(518,notification);
        report(null,false);
    }

    private Notification buildNotification() {
        Notification.Builder b=new Notification.Builder(this,channel)
            .setCategory(Notification.CATEGORY_TRANSPORT).setShowWhen(false)
            .setSmallIcon(android.R.drawable.ic_media_play).setContentTitle(notificationTitle).setContentText("音乐盒")
            .setVisibility(Notification.VISIBILITY_PUBLIC).setOnlyAlertOnce(true).setOngoing(playing);
        if(useControls && Build.VERSION.SDK_INT>=33) {
            RemoteViews row=new RemoteViews(getPackageName(),R.layout.quarry_controls);
            row.setImageViewResource(R.id.quarry_toggle,playing?R.drawable.quarry_pause:R.drawable.quarry_play);
            row.setContentDescription(R.id.quarry_toggle,playing?"暂停":"播放");
            row.setOnClickPendingIntent(R.id.quarry_prev,control("prev"));
            row.setOnClickPendingIntent(R.id.quarry_toggle,control(playing?"pause":"resume"));
            row.setOnClickPendingIntent(R.id.quarry_next,control("next"));
            // Keep the full row available for centering, without a reserved artwork column.
            b.setSubText(notificationTitle)
                .setStyle(new Notification.DecoratedMediaCustomViewStyle().setMediaSession(session.getSessionToken()))
                .setCustomContentView(row).setCustomBigContentView(row);
        } else {
            // Android 13+ derives system controls from PlaybackState. Older controllers need notification actions.
            b.setLargeIcon(artwork)
                .setStyle(new Notification.MediaStyle().setMediaSession(session.getSessionToken()).setShowActionsInCompactView(0,1,2))
                .addAction(button("prev",R.drawable.quarry_previous,"上一首"))
                .addAction(playing?button("pause",R.drawable.quarry_pause,"暂停"):
                    button("resume",R.drawable.quarry_play,"播放"))
                .addAction(button("next",R.drawable.quarry_next,"下一首"));
        }

        if(Build.VERSION.SDK_INT>=31)
            b.setForegroundServiceBehavior(Notification.FOREGROUND_SERVICE_IMMEDIATE);
        return b.build();
    }

    private void release() {
        main.removeCallbacks(checkpoint);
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
        saveProgress();
        release();
        audio.abandonAudioFocusRequest(focus);
        session.setActive(false);
        session.release();
        service=null;
        playing=false;
        super.onDestroy();
    }
}
