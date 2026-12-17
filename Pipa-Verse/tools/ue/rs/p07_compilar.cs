using UnityEditor; using System.Reflection;
public static class Script { public static string Run() {
  if (!EditorApplication.isCompiling) AssetDatabase.Refresh();
  var r = System.Type.GetType("PipaVerse.Rival, Assembly-CSharp");
  int erros = -1; try { var le = typeof(Editor).Assembly.GetType("UnityEditor.LogEntries"); int e=0,w=0,l=0; var m = le.GetMethod("GetCountsByType", BindingFlags.Static|BindingFlags.Public); var a = new object[]{e,w,l}; m.Invoke(null,a); erros=(int)a[0]; } catch {}
  return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} Desenroscando={r?.GetProperty("Desenroscando")!=null} erros_console={erros} falhou={EditorUtility.scriptCompilationFailed}";
} }
