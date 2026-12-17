using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = new List<string>();
  foreach (var n in new[]{"Postes_ornamentais","Bandeirinhas_Patio"}) {
    var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/" + n); if (!g) { s.Add("sem " + n); continue; } var t = g.transform; var mf = t.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
    s.Add($"{n} lp{t.localPosition:F2} filhos{t.childCount} r{(t.GetComponent<Renderer>()? t.GetComponent<Renderer>().bounds.min.ToString("F1")+".."+t.GetComponent<Renderer>().bounds.max.ToString("F1"):"-")} v{(m?m.vertexCount:0)} asset:{(m?AssetDatabase.GetAssetPath(m):"-")}");
  }
  return string.Join(" | ", s); } }
