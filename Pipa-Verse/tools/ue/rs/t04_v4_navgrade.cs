using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); var mask = (int)System.Type.GetType("PipaVerse.Tri, Assembly-CSharp").GetField("MascaraCenario").GetValue(null);
  foreach (var de in new[] { new Vector3(0, 3, 0), new Vector3(-30, 3, 20), new Vector3(60, 3, 40), new Vector3(10, 3, -20), new Vector3(70, 3, 0), new Vector3(37, 3, 45), new Vector3(-10, 3, 50), new Vector3(80, 3, 20) }) {
    var g = Physics.Raycast(de + Vector3.up * 30f, Vector3.down, out var h, 60f, mask, QueryTriggerInteraction.Ignore) ? h.point : de;
    bool ok = NavMesh.SamplePosition(de, out var n, 6f, NavMesh.AllAreas); bool ok2 = NavMesh.SamplePosition(g, out var n2, 1f, NavMesh.AllAreas);
    sb.AppendLine($"{de}: chão {g.y:F2} ({(h.collider ? h.collider.name : "-")}) | NavMesh a 6 m do ponto y3: {(ok ? n.position.ToString("F1") : "não")} | a 1 m do chão: {(ok2 ? n2.position.ToString("F1") : "não")}"); }
  // grade da Vila (x -80..100, z -100..60 a cada 10 m): pontos de chão aberto com NavMesh a 1 m
  int tot = 0, com = 0; var buracos = new List<string>();
  for (float x = -80; x <= 100; x += 10) for (float z = -100; z <= 60; z += 10) { if (!Physics.Raycast(new Vector3(x, 40, z), Vector3.down, out var h, 80f, mask, QueryTriggerInteraction.Ignore)) continue; if (Vector3.Dot(h.normal, Vector3.up) < 0.9f) continue;
    if (Physics.CheckCapsule(h.point + Vector3.up * 0.5f, h.point + Vector3.up * 1.6f, 0.4f, mask, QueryTriggerInteraction.Ignore)) continue; tot++;
    if (NavMesh.SamplePosition(h.point, out var n, 1f, NavMesh.AllAreas)) com++; else if (buracos.Count < 30) buracos.Add($"({x},{h.point.y:F1},{z} {h.collider.name})"); }
  sb.AppendLine($"grade da Vila: {com}/{tot} pontos de chão livre com NavMesh; sem: {string.Join(" ", buracos)}");
  return sb.ToString(); } }
