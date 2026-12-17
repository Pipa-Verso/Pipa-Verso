// 23/11/2026 (P03): o tipo novo compilou?
public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.GTA4.ColisorDoSetorNoObjeto, Assembly-CSharp");
  return $"ColisorDoSetorNoObjeto={(t != null)} compilando={UnityEditor.EditorApplication.isCompiling} play={UnityEditor.EditorApplication.isPlaying}"; } }
