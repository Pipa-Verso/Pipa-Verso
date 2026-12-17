// T17: Refresh e diz se a CameraRig compilada ainda tem Enquadrar e se há erros de compilação no console
using UnityEditor; using System.Reflection;
public static class Script { public static string Run() {
  if (!EditorApplication.isCompiling) AssetDatabase.Refresh();
  var t = System.Type.GetType("PipaVerse.CameraRig, Assembly-CSharp");
  bool enq = t?.GetMethod("Enquadrar") != null;
  int erros = -1; try { var le = typeof(Editor).Assembly.GetType("UnityEditor.LogEntries"); int e=0,w=0,l=0; var m = le.GetMethod("GetCountsByType", BindingFlags.Static|BindingFlags.Public); var a = new object[]{e,w,l}; m.Invoke(null,a); erros=(int)a[0]; } catch {}
  return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} Enquadrar={enq} erros_console={erros} falhou={EditorUtility.scriptCompilationFailed}";
} }
