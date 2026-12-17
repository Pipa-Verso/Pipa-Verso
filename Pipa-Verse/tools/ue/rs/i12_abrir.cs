// Item 12: abre uma cena (caminho em tools/ue/i12_cena.txt) fora do Play, só se a aberta não tiver mudança não salva.
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: em Play";
  var a = EditorSceneManager.GetActiveScene(); if (a.isDirty) return "RECUSADO: cena " + a.name + " com mudança não salva";
  var p = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/i12_cena.txt").Trim();
  var s = EditorSceneManager.OpenScene(p, OpenSceneMode.Single); return "aberta " + s.name + " (antes " + a.name + ")"; } }
