// 10/11/2026: no Centro, ponto de calçada que fica DEBAIXO de prédio (na build o colisor do prédio só chega com a célula) tem NavMesh perto?
using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() {
  var datas = Resources.LoadAll<NavMeshData>("NavMeshBairros"); var inst = new System.Collections.Generic.List<NavMeshDataInstance>();
  foreach (var d in datas) inst.Add(NavMesh.AddNavMeshData(d));
  var rnd = new System.Random(7); int livres = 0, livresNav = 0, sob = 0, sobNav = 0;
  Vector3 c = new Vector3(371f, 0f, 371.5f); Vector2 meia = new Vector2(160f, 157f);
  for (int i = 0; i < 3000; i++) {
    var q = c + new Vector3((float)(rnd.NextDouble()*2-1)*meia.x, 0, (float)(rnd.NextDouble()*2-1)*meia.y);
    var hits = Physics.RaycastAll(new Vector3(q.x, 250f, q.z), Vector3.down, 400f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
    if (hits.Length == 0) continue; System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
    int k = -1; for (int h = 0; h < hits.Length; h++) { var n = hits[h].collider.name.ToLowerInvariant(); if (n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda")) { k = h; break; } }
    if (k < 0) continue;
    bool nav = NavMesh.SamplePosition(hits[k].point, out _, 1.2f, NavMesh.AllAreas);
    if (k == 0) { livres++; if (nav) livresNav++; } else { sob++; if (nav) sobNav++; }
  }
  foreach (var x in inst) NavMesh.RemoveNavMeshData(x);
  return $"navmesh {datas.Length} | calçada livre {livres} (com NavMesh {livresNav}) | calçada DEBAIXO de outra coisa {sob} (com NavMesh {sobNav})"; } }
