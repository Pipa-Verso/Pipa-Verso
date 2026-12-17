// 16/10/2026: confere a Cutscene 1 importada (VideoClip em Resources/Cutscenes) e o método no Jogo — só leitura, fora do Play
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  var c = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>("Assets/PipaVerse/Resources/Cutscenes/Cutscene1.mp4");
  var t = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp");
  var m = t?.GetMethod("JogoNovoComCutscene", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
  return c == null ? "SEM CLIPE" : $"clipe {c.width}x{c.height} {c.length:0.0}s audio={c.audioTrackCount} metodo={(m != null)} play={EditorApplication.isPlaying}";
} }
