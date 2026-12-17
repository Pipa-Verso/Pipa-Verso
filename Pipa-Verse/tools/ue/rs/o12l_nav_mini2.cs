// O12L (16/11): só lê. Teste: NavMesh pequeno em volta de uma casa da Praça com a caixa não-andável; amostra no meio dela.
// Compara: (a) limites em volta da casa; (b) limites do bairro Praca inteiro (como o o12l_nav2).
using UnityEngine; using UnityEngine.AI; using UnityEditor; using Unity.AI.Navigation; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var h = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t => t.name == "CasaNova_VilaPraca_0152_Vila_Casa2_c4");
  var cols = h.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled && c.bounds.size.y > 2f).ToList(); var bb = cols[0].bounds; foreach (var c in cols) bb.Encapsulate(c.bounds);
  var sb = new StringBuilder(); var sup = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None).ToList();
  foreach (var caso in new[] { "casa", "bairro" }) {
    var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
    var lim = caso == "casa" ? new Bounds(bb.center, new Vector3(40, 60, 40)) : new Bounds(new Vector3(771f, 40f, 40f), new Vector3(382f, 140f, 260f));
    var f = new List<NavMeshBuildSource>(); NavMeshBuilder.CollectSources(lim, PipaVerse.Tri.MascaraCenario, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), f);
    f.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = Matrix4x4.TRS(bb.center, Quaternion.identity, Vector3.one), size = new Vector3(bb.size.x - 1.2f, bb.size.y, bb.size.z - 1.2f), area = 1 });
    var d = NavMeshBuilder.BuildNavMeshData(cfg, f, lim, Vector3.zero, Quaternion.identity);
    NavMesh.RemoveAllNavMeshData(); var inst = NavMesh.AddNavMeshData(d);
    bool ok = NavMesh.SamplePosition(new Vector3(bb.center.x, 0.2f, bb.center.z), out var hh, 0.4f, NavMesh.AllAreas);
    sb.Append($"{caso}: fontes {f.Count}, no meio da casa: {(ok ? "NavMesh área " + hh.mask : "sem NavMesh")}\n"); NavMesh.RemoveNavMeshData(inst); }
  foreach (var s in sup) { s.enabled = false; s.enabled = true; }
  return sb.ToString(); } }
