using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("ReeloCityBairros");
  var g = raiz.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && System.Text.RegularExpressions.Regex.IsMatch(f.name, "Arvore|Palmeira|Arbusto|Samambaia|Bananeira|Folhag", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
    .GroupBy(f => f.sharedMesh).OrderByDescending(x => x.Count()).Take(25);
  return string.Join("\n", g.Select(x => { var f = x.First(); var sz = Vector3.Scale(x.Key.bounds.size, f.transform.lossyScale); return $"{x.Key.name} x{x.Count()} tam {sz} tris {x.Key.triangles.Length / 3} mats {string.Join(",", f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m ? m.name : "-"))} ex {f.name} sub {x.Key.subMeshCount}"; }));
} }
