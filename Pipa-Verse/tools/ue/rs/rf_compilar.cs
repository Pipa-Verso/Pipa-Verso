using UnityEditor; using System.Reflection;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "play=True — NÃO compilei";
  if (!EditorApplication.isCompiling) AssetDatabase.Refresh();
  int erros = -1; try { var le = typeof(Editor).Assembly.GetType("UnityEditor.LogEntries"); var m = le.GetMethod("GetCountsByType", BindingFlags.Static|BindingFlags.Public); var a = new object[]{0,0,0}; m.Invoke(null,a); erros=(int)a[0]; } catch {}
  return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} erros_console={erros} falhou={EditorUtility.scriptCompilationFailed}";
} }
