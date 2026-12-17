using System.Linq; using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var s = ""; var raiz = SceneManager.GetActiveScene().GetRootGameObjects();
  s += "raizes: " + string.Join(", ", raiz.Select(r => r.name + "(" + r.transform.childCount + ")")) + " || ";
  var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var f = typeof(PipaVerse.Jogo).GetField("spawn", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
  s += "spawn=" + (f != null ? f.GetValue(jogo)?.ToString() : "?");
  return s; } }
