using UnityEngine;
public static class Script { public static string Run() { var s = "";
  foreach (var p in new[] { "sacola", "folhas", "varal", "pipas" }) { var n = "pose_ler_vento_" + p; var ta = Resources.Load<TextAsset>(n);
    s += $"{n}: {(ta != null ? ta.text.Length / 1024 + " KB" : "FALTA")} quadros={PipaVerse.PoseCalculadaGenies.Quadros(n)}; "; }
  var t = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"); var m = t != null ? t.GetMethod("ObservarPista", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) : null;
  return s + " ObservarPista compilado=" + (m != null); } }
