// 21/10/2026 T26: só leitura — pisos planos (altura < 1,5 m, área > 4 m²) fora do R1 na Laje Nova
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var b = r.bounds; if (b.center.x < -200 || b.center.x > 180 || b.center.z < 190 || b.center.z > 470) continue;
    if (b.size.y > 1.5f || b.size.x * b.size.z < 4) continue;
    string path = r.name; var t = r.transform.parent; while (t) { path = t.name + "/" + path; t = t.parent; }
    if (path.Contains("LN_R1_Ruas")) continue;
    var mf = r.GetComponent<MeshFilter>();
    sb.AppendLine($"{path}\t{string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name))}\tc={b.center.x:F1},{b.center.y:F2},{b.center.z:F1}\ts={b.size.x:F1},{b.size.y:F2},{b.size.z:F1}\tv={(mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : 0)}\tcol={(r.GetComponent<Collider>() ? r.GetComponent<Collider>().GetType().Name : "-")}"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T26_calcadas_malfeitas/ln_pisos.tsv", sb.ToString()); return "ok"; } }
