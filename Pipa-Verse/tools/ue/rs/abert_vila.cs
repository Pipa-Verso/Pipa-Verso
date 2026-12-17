using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var v = GameObject.Find("ReeloCityBairros/Bairro_Vila").transform;
  var g = v.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && System.Text.RegularExpressions.Regex.IsMatch(f.name + f.sharedMesh.name, "janela|porta|window|door|vaso|planta|ikea", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
    .GroupBy(f => f.sharedMesh).OrderByDescending(x => x.Count()).Take(20);
  return string.Join("\n", g.Select(x => { var f = x.First(); return $"{x.Key.name} x{x.Count()} tam {x.Key.bounds.size} esc {f.transform.lossyScale} tris {x.Key.triangles.Length/3} ex {f.name} pai {f.transform.parent.name} mats {string.Join(",", f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m ? m.name : "-"))}"; }));
} }
