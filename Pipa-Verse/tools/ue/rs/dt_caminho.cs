using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() {
  var a = new Vector3(-45.8f, 0.16f, 56f); var b = new Vector3(-31.8f, -0.08f, 47f); var p = new NavMeshPath();
  NavMesh.SamplePosition(a, out var ha, 2f, NavMesh.AllAreas); NavMesh.SamplePosition(b, out var hb, 2f, NavMesh.AllAreas);
  NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, p); float L = 0; for (int i = 1; i < p.corners.Length; i++) L += (p.corners[i] - p.corners[i - 1]).magnitude;
  return $"caminho {p.status} {L:F0} m (reta {Vector3.Distance(a, b):F0} m), {p.corners.Length} cantos; fim {(p.corners.Length > 0 ? p.corners[p.corners.Length - 1].ToString("F1") : "-")}"; } }
