// T9: religa (SetActive false→true) os objetos mexidos, para o editor reenviar a malha nova à GPU (não grava nada)
using UnityEngine; using UnityEditor;
public static class Script { public static string Run(){
  if (EditorApplication.isPlaying) return "em Play";
  foreach (var c in new[]{ "ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras" }) { var g = GameObject.Find(c); g.SetActive(false); g.SetActive(true); }
  EditorApplication.QueuePlayerLoopUpdate(); SceneView.RepaintAll(); UnityEditorInternal.InternalEditorUtility.RepaintAllViews(); return "religado";
} }
