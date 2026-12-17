using UnityEngine; using UnityEngine.AI; using System.Linq;
public static class Script { public static string Run() {
  string s = "";
  foreach (var (a, b) in new[] { (new Vector3(4,0.2f,56.5f), new Vector3(-6,0,122.7f)), (new Vector3(4,0.2f,56.5f), new Vector3(4,0,66)), (new Vector3(4,0,66), new Vector3(-6,0,122.7f)) }) {
    NavMesh.SamplePosition(a, out var ha, 4, NavMesh.AllAreas); NavMesh.SamplePosition(b, out var hb, 4, NavMesh.AllAreas);
    var p = new NavMeshPath(); NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, p);
    float L = 0; for (int i = 1; i < p.corners.Length; i++) L += Vector3.Distance(p.corners[i-1], p.corners[i]);
    s += $"{a}->{b}: hit {ha.hit}/{hb.hit} {p.status} L={L:F0} cantos={string.Join(" ", p.corners.Select(c => $"({c.x:F0},{c.z:F0})"))}\n";
  }
  var t = GameObject.Find("ReeloCityBairros/Bairro_Arena/Entrada_Norte"); if (t) { var rs = t.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); s += $"Entrada_Norte {bb.center} {bb.size}\n"; }
  return s;
} }
