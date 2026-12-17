using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var tri = NavMesh.CalculateTriangulation(); var sb = new StringBuilder();
  if (tri.vertices.Length == 0) return "sem navmesh";
  var b = new Bounds(tri.vertices[0], Vector3.zero); foreach (var v in tri.vertices) b.Encapsulate(v);
  sb.AppendLine($"verts {tri.vertices.Length} tris {tri.indices.Length / 3} bounds min {b.min} max {b.max}");
  // área por região (grade 100 m)
  var cel = new System.Collections.Generic.Dictionary<(int,int), float>();
  for (int i = 0; i < tri.indices.Length; i += 3) { var a = tri.vertices[tri.indices[i]]; var c = tri.vertices[tri.indices[i+1]]; var d = tri.vertices[tri.indices[i+2]];
    float ar = Vector3.Cross(c - a, d - a).magnitude / 2; var m = (a + c + d) / 3; var k = (Mathf.FloorToInt(m.x / 100), Mathf.FloorToInt(m.z / 100)); cel[k] = (cel.TryGetValue(k, out var x) ? x : 0) + ar; }
  foreach (var kv in cel.OrderBy(k => k.Key.Item2).ThenBy(k => k.Key.Item1)) sb.Append($"[{kv.Key.Item1*100},{kv.Key.Item2*100}]={kv.Value:F0} ");
  sb.AppendLine();
  var pares = new[] { (new Vector3(25,0,58), new Vector3(-26,6,-26)), (new Vector3(25,0,58), new Vector3(812,0,250)), (new Vector3(25,0,58), new Vector3(371,3,49)), (new Vector3(25,0,58), new Vector3(-9,0.4f,282)) };
  foreach (var (o, dd) in pares) {
    bool ho = NavMesh.SamplePosition(o, out var ho2, 5, NavMesh.AllAreas), hd = NavMesh.SamplePosition(dd, out var hd2, 8, NavMesh.AllAreas);
    var p = new NavMeshPath(); bool ok = ho && hd && NavMesh.CalculatePath(ho2.position, hd2.position, NavMesh.AllAreas, p);
    float len = 0; for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i-1], p.corners[i]);
    sb.AppendLine($"{o}->{dd}: origem={ho} destino={hd} status={p.status} cantos={p.corners.Length} comp={len:F0}");
  }
  return sb.ToString();
} }
