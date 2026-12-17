using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var I = System.Globalization.CultureInfo.InvariantCulture;
  var lotes = System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/predios_centro/lotes_trocados.txt").Where(l => l.Contains("|")).Select(l => { var a = l.Split('|'); var b = new Bounds(); b.SetMinMax(new Vector3(float.Parse(a[1], I), float.Parse(a[2], I), float.Parse(a[3], I)), new Vector3(float.Parse(a[4], I), float.Parse(a[5], I), float.Parse(a[6], I))); return b; }).ToList();
  var sb = new System.Text.StringBuilder(); int n = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    if (r.name.StartsWith("Arvore") || r.name.StartsWith("Palmeira") || r.name.StartsWith("Chao") || cam.Contains("/PrediosNovos/") || cam.Contains("/PrediosReais/") || cam.Contains("MalhaViaria")) continue;
    int k = lotes.Count(b => b.Intersects(r.bounds) && r.bounds.max.y > b.min.y + 1.5f);
    if (k == 0) continue;
    var mf = r.GetComponent<MeshFilter>(); var mats = string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name).Distinct().Take(4));
    if (++n <= 40) sb.Append($"\n{cam} | lotes={k} | tam={r.bounds.size.x:F0}x{r.bounds.size.y:F0}x{r.bounds.size.z:F0} | malha={(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")} | {mats}");
  }
  return n + " renderers que tocam lotes trocados:" + sb;
} }
