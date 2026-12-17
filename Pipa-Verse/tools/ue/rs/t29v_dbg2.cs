using UnityEngine; using System.Linq; using PipaVerse;
public static class Script { public static string Run() {
  var J = Jogador.Atual; var p = J.transform.position; string s = "pos=" + p.ToString("0.0");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; if ((r.bounds.center - p).sqrMagnitude > 4f) continue; var t = r.transform; string cam = t.name; while (t.parent != null) { t = t.parent; cam = t.name + "/" + cam; } s += " | " + r.GetType().Name + " " + cam + " lay=" + r.gameObject.layer; }
  return s; } }
