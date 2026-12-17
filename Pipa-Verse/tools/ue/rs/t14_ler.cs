// [20/10/2026] T14 — só leitura: o que existe na Rua do Pátio (Laje Nova), x -20..115, z 290..352
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var I = System.Globalization.CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder(); int n = 0;
  var B = new Bounds(); B.SetMinMax(new Vector3(-20, -5, 290), new Vector3(115, 30, 352));
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || !r.gameObject.activeInHierarchy || !r.bounds.Intersects(B)) continue;
    string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null; var b = r.bounds;
    sb.Append($"{cam}\t{(m ? m.name + "|" + AssetDatabase.GetAssetPath(m) : "-")}\t{(m ? m.vertexCount : 0)}\t{string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "NULL"))}\t{b.min.x.ToString("F2", I)},{b.min.y.ToString("F2", I)},{b.min.z.ToString("F2", I)}\t{b.max.x.ToString("F2", I)},{b.max.y.ToString("F2", I)},{b.max.z.ToString("F2", I)}\t{(r.GetComponent<Collider>() ? 1 : 0)}\n"); n++;
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T14/cena_trecho.tsv", sb.ToString());
  return "renderers " + n;
} }
