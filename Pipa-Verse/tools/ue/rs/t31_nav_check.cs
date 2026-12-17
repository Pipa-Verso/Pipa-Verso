using UnityEngine; using UnityEngine.AI; using System.Linq;
// 29/10 T31: SÓ LEITURA — o NavMesh de dentro da planta dos 11 prédios novos é ilha fechada? (caminho completo da calçada até o miolo = NPC entra)
public static class Script { public static string Run() { var r = ""; var pai = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Centro/PrediosNovos");
  foreach (Transform t in pai) { if (!t.name.StartsWith("Predio_T31_")) continue;
    var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
    if (!NavMesh.SamplePosition(new Vector3(b.center.x, b.min.y, b.center.z), out var dentro, 2f, NavMesh.AllAreas)) { r += t.name + ": sem navmesh no miolo; "; continue; }
    var fr = t.forward; Vector3 fora = Vector3.zero; bool ok = false;
    foreach (var d in new[] { fr, -fr, t.right, -t.right }) { var p = b.center + d * (Mathf.Max(b.extents.x, b.extents.z) + 3f); p.y = b.min.y;
      if (NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas)) { fora = h.position; ok = true; break; } }
    if (!ok) { r += t.name + ": sem calçada perto; "; continue; }
    var path = new NavMeshPath(); NavMesh.CalculatePath(fora, dentro.position, NavMesh.AllAreas, path);
    r += $"{t.name}: caminho calçada→miolo={path.status}; "; }
  return r; } }
