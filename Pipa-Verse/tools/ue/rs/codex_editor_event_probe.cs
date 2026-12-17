using System.IO;
using UnityEditor;
public static class CodexEditorEventProbe {
 public static string Run(){ var due=EditorApplication.timeSinceStartup+3.0; EditorApplication.CallbackFunction tick=null; tick=()=>{ if(EditorApplication.timeSinceStartup<due)return; EditorApplication.update-=tick; File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/codex_editor_event_probe.txt", "tick fired"); }; EditorApplication.update+=tick; return "scheduled"; }
}