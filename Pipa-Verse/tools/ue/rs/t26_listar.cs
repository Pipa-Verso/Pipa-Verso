// 21/10/2026 T26: só leitura — lista renderers com material de calçada
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); int n = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var mats = r.sharedMaterials.Where(m => m).Select(m => m.name).ToArray();
    if (!mats.Any(m => m.ToLower().Contains("calc") || m.ToLower().Contains("concrete") || m.ToLower().Contains("passeio"))) continue;
    var mf = r.GetComponent<MeshFilter>(); var mesh = mf ? mf.sharedMesh : null;
    string path = r.name; var t = r.transform.parent; while (t) { path = t.name + "/" + path; t = t.parent; }
    var b = r.bounds;
    sb.AppendLine($"{path}\t{string.Join(",", mats)}\t{(mesh ? mesh.name : "-")}\tv={(mesh ? mesh.vertexCount : 0)}\tc={b.center.x:F1},{b.center.y:F1},{b.center.z:F1}\ts={b.size.x:F1},{b.size.y:F1},{b.size.z:F1}\tativo={r.gameObject.activeInHierarchy}");
    n++;
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T26_calcadas_malfeitas/lista_calcadas.tsv", sb.ToString());
  return "n=" + n;
}}
