using UnityEditor; using System.Reflection;
public static class Script { public static string Run() {
  if (!EditorApplication.isCompiling) AssetDatabase.Refresh();
  var t = System.Type.GetType("PipaVerse.UI.MetrosPipa, Assembly-CSharp");
  var c = System.Type.GetType("PipaVerse.CombateLinha, Assembly-CSharp");
  int erros = -1; try { var le = typeof(Editor).Assembly.GetType("UnityEditor.LogEntries"); int e=0,w=0,l=0; var m = le.GetMethod("GetCountsByType", BindingFlags.Static|BindingFlags.Public); var a = new object[]{e,w,l}; m.Invoke(null,a); erros=(int)a[0]; } catch {}
  return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} MetrosPipa={t!=null} MesmaAltura={c?.GetMethod("MesmaAltura")!=null} erros_console={erros} falhou={EditorUtility.scriptCompilationFailed}";
} }
