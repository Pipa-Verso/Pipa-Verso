// T27 (23/11): Refresh e diz se a CameraRig compilada já tem SeguirPipaPrimeiraPessoa e se a compilação falhou
using UnityEditor; using System.Reflection;
public static class Script { public static string Run() {
  if (!EditorApplication.isCompiling) AssetDatabase.Refresh();
  var t = System.Type.GetType("PipaVerse.CameraRig, Assembly-CSharp");
  bool novo = t?.GetMethod("SeguirPipaPrimeiraPessoa", BindingFlags.Instance|BindingFlags.NonPublic) != null && t.GetField("recuoOlhoPipa") != null;
  return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} SeguirPipaFP={novo} falhou={EditorUtility.scriptCompilationFailed}";
} }
