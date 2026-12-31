package com.quarry.music;

import android.app.Activity;
import android.app.Fragment;
import android.content.*;
import android.database.Cursor;
import android.net.Uri;
import android.provider.OpenableColumns;
import android.provider.DocumentsContract;
import android.provider.DocumentsContract.Document;
import java.util.ArrayDeque;
import java.util.HashSet;
import org.json.*;
import java.io.*;

// Keep document grants rather than copying the user's library.
public class Picker extends Fragment {
    private String receiver,cache;
    private int slot;

    public static void image(Activity host,String target,int id,String dir) {
        host.runOnUiThread(()->{
            Picker picker=attach(host);
            picker.receiver=target;
            picker.cache=dir;
            picker.slot=id;
            Intent intent=new Intent(Intent.ACTION_GET_CONTENT).addCategory(Intent.CATEGORY_OPENABLE)
                .setType("image/*").putExtra(Intent.EXTRA_MIME_TYPES,new String[]{"image/png","image/jpeg"});
            try { picker.startActivityForResult(intent,2); }
            catch(ActivityNotFoundException e) { notifyImage(target,-1); }
        });
    }

    private static void notifyImage(String target,int result) {
        try {
            Class.forName("com.unity3d.player.UnityPlayer")
                .getMethod("UnitySendMessage",String.class,String.class,String.class)
                .invoke(null,target,"OnQuarryImage",Integer.toString(result));
        } catch(Exception e) { android.util.Log.e("Quarry","Image result",e); }
    }

    private static Picker attach(Activity host) {
        Picker picker=(Picker)host.getFragmentManager().findFragmentByTag("quarry.picker");
        if(picker==null) {
            picker=new Picker();
            host.getFragmentManager().beginTransaction().add(picker,"quarry.picker").commitNow();
        }
        return picker;
    }

    static void choose(Activity host,boolean album) {
        Picker picker=attach(host);
        Intent intent=new Intent(album?Intent.ACTION_OPEN_DOCUMENT_TREE:Intent.ACTION_GET_CONTENT)
            .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION);
        if(!album) intent.addCategory(Intent.CATEGORY_OPENABLE).setType("audio/*")
            .putExtra(Intent.EXTRA_ALLOW_MULTIPLE,true);
        Intent chooser=Intent.createChooser(intent,album?"选择文件管理器导入文件夹":"选择文件管理器导入音乐");
        if(!album) {
            // Keep the document picker available alongside GET_CONTENT-only file managers.
            Intent documents=new Intent(intent).setAction(Intent.ACTION_OPEN_DOCUMENT);
            chooser.putExtra(Intent.EXTRA_INITIAL_INTENTS,new Intent[]{documents});
        }
        try { picker.startActivityForResult(chooser,album?3:1); }
        catch(ActivityNotFoundException e) { PlayerService.report(null,true); }
    }

    private static File importDir(Context app) {
        return new File(app.getNoBackupFilesDir(),"music-imports");
    }

    private static Uri keepTrack(Context app,Uri uri) throws IOException {
        ContentResolver resolver=app.getContentResolver();
        try {
            resolver.takePersistableUriPermission(uri,Intent.FLAG_GRANT_READ_URI_PERMISSION);
            return uri;
        } catch(SecurityException temporary) {
            // GET_CONTENT may grant access only until this activity closes.
            File dir=importDir(app);
            if(!dir.mkdirs() && !dir.isDirectory()) throw new IOException();
            File dest=new File(dir,java.util.UUID.nameUUIDFromBytes(uri.toString()
                .getBytes(java.nio.charset.StandardCharsets.UTF_8))+".audio");
            File part=File.createTempFile("track",".tmp",dir);
            try {
                try(InputStream in=resolver.openInputStream(uri); OutputStream out=new FileOutputStream(part)) {
                    if(in==null) throw new IOException();
                    byte[] buffer=new byte[65536];
                    int n;
                    while((n=in.read(buffer))!=-1) out.write(buffer,0,n);
                }
                if(part.length()==0 || !part.renameTo(dest)) throw new IOException();
                return Uri.fromFile(dest);
            } finally { part.delete(); }
        }
    }

    static void removeCopy(Context app,Uri uri) {
        if(!"file".equals(uri.getScheme()) || uri.getPath()==null) return;
        File file=new File(uri.getPath());
        if(importDir(app).equals(file.getParentFile()) && file.getName().matches("[0-9a-f-]{36}[.]audio"))
            file.delete();
    }

    private static void album(ContentResolver resolver,Uri tree,JSONArray tracks) throws Exception {
        ArrayDeque<String> dirs=new ArrayDeque<>();
        HashSet<String> seen=new HashSet<>();
        dirs.add(DocumentsContract.getTreeDocumentId(tree));
        String[] projection={Document.COLUMN_DOCUMENT_ID,Document.COLUMN_DISPLAY_NAME,Document.COLUMN_MIME_TYPE};
        while(!dirs.isEmpty()) {
            String parent=dirs.removeFirst();
            if(!seen.add(parent)) continue;
            Uri children=DocumentsContract.buildChildDocumentsUriUsingTree(tree,parent);
            try(Cursor c=resolver.query(children,projection,null,null,null)) {
                if(c==null) continue;
                while(c.moveToNext()) {
                    String id=c.getString(0),name=c.getString(1),mime=c.getString(2);
                    if(Document.MIME_TYPE_DIR.equals(mime)) dirs.addLast(id);
                    else if(name!=null && name.matches("(?i).+[.](mp3|wav|ogg|m4a|flac|aac|opus)"))
                        tracks.put(new JSONObject().put("id",DocumentsContract.buildDocumentUriUsingTree(tree,id).toString())
                            .put("title",name));
                }
            }
        }
    }

    @Override public void onActivityResult(int request,int result,Intent data) {
        super.onActivityResult(request,result,data);
        if(request==2 && result==Activity.RESULT_OK && data!=null && receiver!=null && getActivity()!=null) {
            Uri uri=data.getData();
            ContentResolver resolver=getActivity().getContentResolver();
            int id=slot;
            String target=receiver;
            File file=new File(cache,"quarry"+id);
            new Thread(()->{
                try {
                    if(uri==null || !"content".equals(uri.getScheme())) throw new IOException();
                    try(InputStream in=resolver.openInputStream(uri); OutputStream out=new FileOutputStream(file)) {
                        byte[] bytes=new byte[32768];
                        int n,total=0;
                        while((n=in.read(bytes))!=-1) {
                            if((total+=n)>8388608) throw new IOException();
                            out.write(bytes,0,n);
                        }
                    }
                    notifyImage(target,id);
                } catch(Exception e) { file.delete(); notifyImage(target,-1); }
            },"QuarryImage").start();
            return;
        }
        if((request==1 || request==3) && result==Activity.RESULT_OK && data!=null && getActivity()!=null) {
            Context app=getActivity().getApplicationContext();
            ContentResolver resolver=app.getContentResolver();
            new Thread(()->{
                android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_BACKGROUND);
                JSONArray tracks=new JSONArray();
                ClipData clips=data.getClipData();
                boolean error=false;
                for(int i=0;i<(clips==null?1:clips.getItemCount());i++) {
                    Uri uri=clips==null?data.getData():clips.getItemAt(i).getUri();
                    try {
                        if(uri==null || !"content".equals(uri.getScheme())) { error=true; continue; }
                        if(request==3) {
                            resolver.takePersistableUriPermission(uri,Intent.FLAG_GRANT_READ_URI_PERMISSION);
                            album(resolver,uri,tracks);
                            continue;
                        }
                        String name=uri.getLastPathSegment();
                        try(Cursor c=resolver.query(uri,new String[]{OpenableColumns.DISPLAY_NAME},null,null,null)) {
                            if(c!=null && c.moveToFirst()) name=c.getString(0);
                        }
                        catch(IllegalArgumentException ignored) { /* provider has no display column */ }
                        tracks.put(new JSONObject().put("id",keepTrack(app,uri).toString()).put("title",name));
                    } catch(Exception e) { error=true; }
                }
                PlayerService.report(tracks,error);
            },"MusicImport").start();
        }
    }
}
