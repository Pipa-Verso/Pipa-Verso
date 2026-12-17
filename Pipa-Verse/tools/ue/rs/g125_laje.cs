// 18/10/2026: o que há na casa G125 (Digo): objetos com nome G125, caixas, topo, escadas perto; NavMesh no topo.
using System.Linq; using UnityEngine; using UnityEngine.AI;
public static class Script {
  public static string Run() {
    var s = new System.Text.StringBuilder(); var c = new Vector3(-22.7f, 0f, 52.3f);
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      if (!t.name.Contains("G125")) continue;
      var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      s.Append(t.name + " " + b.center.ToString("F1") + " tam " + b.size.ToString("F1") + " | "); }
    s.Append(" ESCADAS: ");
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      if ((t.name.ToLower().Contains("escada")) && Vector3.Distance(new Vector3(t.position.x,0,t.position.z), c) < 15f) s.Append(t.name + " " + t.position.ToString("F1") + " | ");
    s.Append(" NAVMESH: ");
    for (float y = 2f; y < 12f; y += 0.5f) if (NavMesh.SamplePosition(c + Vector3.up * y, out var h, 0.6f, NavMesh.AllAreas)) s.Append(h.position.ToString("F2") + " ");
    return s.ToString().Replace("\"", "'"); } }
