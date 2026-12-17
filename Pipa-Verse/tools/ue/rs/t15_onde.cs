// T15 31/10 — onde estão a tesoura largada, a bancada e os engradados (no Play)
using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    var s = new System.Text.StringBuilder();
    foreach (var g in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent == null && (t.name.StartsWith("trabalho_") || t.name.StartsWith("Pipa_bancada") || t.name.StartsWith("rabiola_"))))
    { var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      s.Append(g.name + " min" + b.min.ToString("F3") + " max" + b.max.ToString("F3") + " | "); }
    var c = new Vector3(-22.1f, 0.2f, 46.9f);
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => (r.bounds.center - c).magnitude < 1.2f && r.bounds.size.magnitude > 0.3f && r.bounds.size.magnitude < 1.5f && !r.name.StartsWith("trabalho_")).Take(12))
      s.Append("\n" + r.name + " min" + r.bounds.min.ToString("F3") + " max" + r.bounds.max.ToString("F3"));
    return s.ToString();
  }
}
