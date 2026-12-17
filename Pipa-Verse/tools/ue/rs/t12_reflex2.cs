using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"); var ci = System.Type.GetType("PipaVerse.CameraInterior, Assembly-CSharp");
  var f = BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
  return $"VigiarHall={j?.GetMethod("VigiarHall", f) != null} NoHall={j?.GetMethod("NoHall", f) != null} SalaAtual={ci?.GetProperty("SalaAtual", f) != null}"; } }
