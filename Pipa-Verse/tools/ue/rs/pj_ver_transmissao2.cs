using UnityEngine; using System.Text; using System.Collections.Generic;
public static class Script {
  static int R(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
  public static string Run() {
  if (Application.isPlaying) return "em Play";
  var r = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Linha_Transmissao/Cabos_LT_138kV");
  var s = new StringBuilder();
  foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true)) {
    var m = mf.sharedMesh; var vs = m.vertices; var tri = m.triangles; var M = mf.transform.localToWorldMatrix;
    for (int i = 0; i < vs.Length; i++) vs[i] = M.MultiplyPoint3x4(vs[i]);
    var p = new int[vs.Length]; for (int i = 0; i < p.Length; i++) p[i] = i;
    for (int i = 0; i + 2 < tri.Length; i += 3) { int a = R(p, tri[i]), b = R(p, tri[i+1]), c = R(p, tri[i+2]); p[b] = a; p[R(p, c)] = a; }
    var g = new Dictionary<int, List<int>>(); for (int i = 0; i < vs.Length; i++) { int k = R(p, i); if (!g.ContainsKey(k)) g[k] = new List<int>(); g[k].Add(i); }
    s.Append($"{mf.name} ({mf.gameObject.name}) v={vs.Length} tri={tri.Length/3} comp={g.Count}: ");
    int n = 0; foreach (var l in g.Values) { if (n++ > 8) break; var b = new Bounds(vs[l[0]], Vector3.zero); foreach (var i in l) b.Encapsulate(vs[i]); s.Append($"[{l.Count}v {b.size:F1}] "); }
    s.Append(" | ");
  }
  return s.ToString(); } }
