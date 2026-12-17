// 20/10/2026: cutscenes de introdução — Refresh e confere se os 8 vídeos entraram em Resources/Cutscenes
using UnityEditor; using UnityEngine; using UnityEngine.Video;
public static class Script { public static string Run() {
  AssetDatabase.Refresh();
  var s = "";
  foreach (var id in new[] { "P3", "21a", "21b", "25" })
    for (int k = 1; k <= 2; k++) {
      var c = AssetDatabase.LoadAssetAtPath<VideoClip>($"Assets/PipaVerse/Resources/Cutscenes/Intro_{id}_{k}.mp4");
      s += $"{id}_{k}=" + (c != null ? $"{c.width}x{c.height} {c.length:0.0}s" : "FALTA") + "; ";
    }
  return $"play={EditorApplication.isPlaying} compilando={EditorApplication.isCompiling} | {s}"; } }
