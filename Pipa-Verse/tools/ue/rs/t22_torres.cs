// t22 (12/11/2026): só leitura - torres do Centro (Torre_T*): posição, caixa, peças, materiais, LODGroup
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder($"play={Application.isPlaying}\n");
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name.StartsWith("Torre_T")).OrderBy(x => x.name)) {
    var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) { sb.Append(t.name + " sem renderer\n"); continue; }
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    string p = t.name; var q = t; while (q.parent) { q = q.parent; p = q.name + "/" + p; }
    sb.Append($"{p} ativo={t.gameObject.activeInHierarchy} lod={(t.GetComponentInParent<LODGroup>()!=null||t.GetComponentsInChildren<LODGroup>(true).Length>0)} c={b.center.x:F1},{b.min.y:F1},{b.center.z:F1} s={b.size.x:F1}x{b.size.y:F1}x{b.size.z:F1}\n");
    foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); sb.Append($"   {r.name} on={r.enabled&&r.gameObject.activeInHierarchy} tri={(mf&&mf.sharedMesh?mf.sharedMesh.triangles.Length/3:0)} mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name:"-")} mats={string.Join(",", r.sharedMaterials.Where(m=>m).Select(m=>m.name+"["+(m.HasProperty("_BaseMap")&&m.GetTexture("_BaseMap")?m.GetTexture("_BaseMap").name:"-")+"]"))}\n"); }
  }
  return sb.ToString();
}}
