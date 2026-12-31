#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PenguinQuarry
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed partial class QuarryGame
    {
        // Edit mode builds only the shared visual tree. No audio, input, timers or save writes.
        static QuarryGame preview;
        static double nextPreviewCheck;

        [InitializeOnLoadMethod]
        static void RegisterPreview()
        {
            EditorApplication.update+=UpdatePreview;
            AssemblyReloadEvents.beforeAssemblyReload+=ClearPreview;
            EditorApplication.playModeStateChanged+=state =>
            {
                if(state==PlayModeStateChange.ExitingEditMode) ClearPreview();
            };
            EditorSceneManager.sceneClosing+=(scene,_) =>
            {
                if(preview && preview.gameObject.scene==scene) ClearPreview();
            };
        }

        static void UpdatePreview()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || EditorApplication.timeSinceStartup<nextPreviewCheck) return;
            nextPreviewCheck=EditorApplication.timeSinceStartup+.2;
            var scene=SceneManager.GetActiveScene();
            if(preview && (preview.gameObject.scene!=scene || !preview.isActiveAndEnabled ||
                !preview.screen || !preview.canvas)) ClearPreview();
            if(!preview)
            {
                if(!scene.isLoaded || PrefabStageUtility.GetCurrentPrefabStage()!=null) return;
                foreach(var obj in scene.GetRootGameObjects())
                {
                    var game=obj.GetComponentInChildren<QuarryGame>();
                    if(!game || !game.isActiveAndEnabled || !game.canvas) continue;
                    preview=game;
                    game.run=QuarrySave.ReadRun();
                    game.music=QuarryMusic.ReadPlaylist();
                    game.BuildInterface();
                    game.LayoutPreview();
                    game.Refresh();
                    game.DrawPlayer();
                    EditorApplication.QueuePlayerLoopUpdate();
                    SceneView.RepaintAll();
                    break;
                }
            }
            else if(preview.safe!=preview.canvas.pixelRect)
            {
                preview.LayoutPreview();
                EditorApplication.QueuePlayerLoopUpdate();
            }
        }

        void LayoutPreview()
        {
            // Hovering the Game view can make Screen report the dock size instead of the render target.
            var rect=canvas.pixelRect;
            Layout(rect,Vector2Int.RoundToInt(rect.size));
        }

        static void ClearPreview()
        {
            if(!preview) return;
            if(preview.screen) DestroyImmediate(preview.screen.gameObject);
            if(preview.mineral) DestroyImmediate(preview.mineral);
            preview.ui?.Dispose();
            preview.ui=null;
            preview.music=null;
            preview.run=null;
            preview=null;
        }
    }
}
#endif
