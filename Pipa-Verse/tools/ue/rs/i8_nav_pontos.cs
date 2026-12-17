// 11/11/2026 (item 8): FORA do Play — exemplos de triângulo andável (área 0) em cima do asfalto: o que há embaixo (todos os colisores)
using System.Collections.Generic; using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() { if (Application.isPlaying) return "em Play";
  var inst = new List<NavMeshDataInstance>(); foreach (var d in Resources.LoadAll<NavMeshData>("NavMeshBairros")) inst.Add(NavMesh.AddNavMeshData(d));
  var sb = new System.Text.StringBuilder(); int n = 0;
  try { var t = NavMesh.CalculateTriangulation();
    for (int i = 0; i < t.indices.Length / 3 && n < 10; i += 37) { if (t.areas[i] != 0) continue; var p0 = t.vertices[t.indices[3 * i]]; var p1 = t.vertices[t.indices[3 * i + 1]]; var p2 = t.vertices[t.indices[3 * i + 2]];
      var m = (p0 + p1 + p2) / 3f; float ar = Vector3.Cross(p1 - p0, p2 - p0).magnitude * 0.5f; if (ar < 2f || !PipaVerse.NavegacaoNpc.NaPista(m)) continue; n++;
      sb.Append($"{m:F1} {ar:F0}m² y-navmesh={m.y:F2}: ");
      foreach (var h in Physics.RaycastAll(m + Vector3.up * 3f, Vector3.down, 6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) sb.Append($"[{h.collider.name} y={h.point.y:F2} camada={h.collider.gameObject.layer}] ");
      sb.Append(" ;; "); } }
  finally { foreach (var i in inst) NavMesh.RemoveNavMeshData(i); }
  return sb.ToString(); } }
