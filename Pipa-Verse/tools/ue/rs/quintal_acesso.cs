using UnityEditor; using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text;
// 16/10/2026: mede (fora do Play) se o quintal da G125 tem acesso a pé: caixa da casa, NavMesh e colisores em volta.
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var casa = GameObject.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.gameObject.activeInHierarchy && r.name.StartsWith("Casa_G125")).ToList();
  var b = casa.Select(r => r.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
  sb.Append($"G125 {b.min} {b.max}; ");
  Physics.SyncTransforms();
  var alvo = new Vector3(-25f, 0f, 45.6f);
  sb.Append(NavMesh.SamplePosition(alvo, out var h, 1.5f, NavMesh.AllAreas) ? $"navmesh no quintal {h.position}; " : "SEM navmesh no quintal; ");
  // caminhos a partir de pontos na frente da casa e nas laterais
  foreach (var p in new[] { new Vector3((b.min.x + b.max.x) / 2, 0, b.max.z + 2), new Vector3(b.min.x - 2, 0, 45.6f), new Vector3(b.max.x + 2, 0, 45.6f), new Vector3(-25, 0, 41f) })
  {
    if (!NavMesh.SamplePosition(p, out var hp, 2f, NavMesh.AllAreas)) { sb.Append($"[{p} sem navmesh] "); continue; }
    var path = new NavMeshPath(); NavMesh.CalculatePath(hp.position, h.position, NavMesh.AllAreas, path);
    float L = 0; for (int i = 1; i < path.corners.Length; i++) L += Vector3.Distance(path.corners[i - 1], path.corners[i]);
    sb.Append($"[{p}: {path.status} {L:0.0} m] ");
  }
  // varredura em x ao longo do quintal: o que bloqueia a 1 m de altura nas laterais
  foreach (var x in new[] { b.min.x - 1.5f, b.max.x + 1.5f })
    foreach (var z in new[] { 43.0f, 45.0f, 47.0f })
    {
      var o = new Vector3(x, 1f, z);
      var cs = Physics.OverlapSphere(o, 0.4f).Where(c => !c.isTrigger).Select(c => c.name).Distinct().Take(3);
      sb.Append($"\n({x:0.0},{z:0.0}): {string.Join(",", cs)}");
    }
  // do quintal para os lados, a 1 m de altura
  foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.back })
    sb.Append(Physics.Raycast(new Vector3(-25, 1, 45.6f), d, out var hit, 30f) ? $"\nraio {d}: {hit.collider.name} a {hit.distance:0.0} m" : $"\nraio {d}: livre 30 m");
  return sb.ToString();
} }
