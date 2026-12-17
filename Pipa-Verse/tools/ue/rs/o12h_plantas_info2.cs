// o12h: o que desenha as vincas/arbustos perto de (885,1) no Play por setores
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var c = new Vector3(885, 1, 1);
  var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => (r.bounds.center - c).sqrMagnitude < 40 * 40)
    .Select(r => (r, mf: r.GetComponent<MeshFilter>())).Where(x => x.mf != null && x.mf.sharedMesh != null && (x.mf.sharedMesh.name.Contains("Vinca") || x.mf.sharedMesh.name.Contains("Arbusto") || x.r.name.Contains("Vinca") || x.r.name.Contains("Arbusto"))).ToList();
  var lods = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(l => (l.transform.position - c).sqrMagnitude < 40 * 40).ToList();
  var outros = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Name.Contains("Planta") || m.GetType().Name.Contains("Instanc")).Select(m => m.GetType().Name + "@" + m.gameObject.scene.name + "/" + m.name).Distinct().Take(15);
  return $"renderers={rs.Count} ex: " + string.Join(" , ", rs.Take(6).Select(x => $"{x.r.gameObject.scene.name}/{x.r.transform.parent?.name}/{x.r.name} mesh={x.mf.sharedMesh.name} tri={x.mf.sharedMesh.GetIndexCount(0)/3}"))
    + $" | lodgroups={lods.Count} ex: " + string.Join(" , ", lods.Take(4).Select(l => $"{l.gameObject.scene.name}/{l.name} n={l.lodCount}")) + " | comps: " + string.Join(" , ", outros);
} }
