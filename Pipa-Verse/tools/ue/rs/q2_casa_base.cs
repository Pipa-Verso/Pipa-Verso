using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var u = GameObject.Find("ReeloCityBairros/CasasNovas/Praca/CasaNova_Praca_0530_Praca_Casa1_c5"); if (!u) return "não achou";
  var hist = new SortedDictionary<int,int>();
  foreach (var r in u.GetComponentsInChildren<MeshRenderer>(false)) {
    var mf = r.GetComponent<MeshFilter>(); var vs = mf.sharedMesh.vertices; var M = r.transform.localToWorldMatrix;
    var ys = vs.Select(v => M.MultiplyPoint3x4(v).y).ToArray();
    sb.AppendLine($"{r.transform.parent?.name}/{r.name} mesh={mf.sharedMesh.name} v={vs.Length} minY={ys.Min():F3} p1={ys.OrderBy(y=>y).ElementAt(ys.Length/100):F3} en={r.enabled}");
    foreach (var y in ys) if (y < 1.2f) { int k = Mathf.FloorToInt(y * 20); hist[k] = hist.TryGetValue(k, out var c) ? c + 1 : 1; }
  }
  sb.AppendLine("hist (5 cm): " + string.Join(" ", hist.Select(kv => $"{kv.Key*0.05f:F2}:{kv.Value}")));
  return sb.ToString();
} }
