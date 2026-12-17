using UnityEngine; using System.Linq; using PipaVerse;
public static class Script { public static string Run() {
  var J = Jogador.Atual; string s = "pos=" + J.transform.position.ToString("0.0");
  foreach (var r in J.GetComponentsInChildren<Renderer>(true)) if (r.enabled) s += " | " + r.GetType().Name + " " + r.name + " vis=" + r.isVisible + " act=" + r.gameObject.activeInHierarchy;
  var ch = J.transform; for (int i = 0; i < ch.childCount; i++) s += " || filho " + ch.GetChild(i).name + " act=" + ch.GetChild(i).gameObject.activeSelf;
  return s; } }
