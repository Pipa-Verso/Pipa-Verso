using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name == "LN_R1_Q2_4_LOD0");
  var m = go.GetComponent<MeshFilter>().sharedMesh; var W = go.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); string s = "";
  for (int k = 0; k < 4; k++) { var g = m.GetIndices(k).Distinct().Select(i => v[i]).Where(p => p.x > 146 && p.x < 152).GroupBy(p => Mathf.Round(p.x * 10) / 10f).Where(x => x.Count() >= 4).OrderBy(x => x.Key).Select(x => $"{x.Key:F1}({x.Count()};z{x.Min(p=>p.z):F2}..{x.Max(p=>p.z):F2};y{x.Min(p=>p.y):F2}..{x.Max(p=>p.y):F2})"); s += $"s{k}: " + string.Join(" ", g) + " | "; }
  return s; } }
