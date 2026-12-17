using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var n in new[]{"Bairro_LajeNova/Predio_B1","Bairro_LajeNova/Predio_M4","Bairro_Parque/Predio_010","Bairro_Centro/Torre_T1_NO_torre_bege","Bairro_Praca/Casa_001"}) {
    var t = GameObject.Find("ReeloCityBairros/" + n); if (!t) { s += n + " -\n"; continue; }
    s += n + ": " + string.Join(" | ", t.GetComponentsInChildren<MeshRenderer>(true).GroupBy(r => System.Text.RegularExpressions.Regex.Replace(r.name, @"[_.]?\d+$", "")).Take(25).Select(g => $"{g.Key}x{g.Count()}[{string.Join(",", g.First().sharedMaterials.Select(m => m ? m.name : "-").Distinct())}] tri{g.First().GetComponent<MeshFilter>().sharedMesh.triangles.Length/3}")) + "\n";
  }
  var cen = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform;
  s += "Centro filhos: " + string.Join(",", cen.Cast<Transform>().Select(c => System.Text.RegularExpressions.Regex.Replace(c.name, @"[_.]?\d+$", "")).Distinct().Take(40));
  return s;
} }
