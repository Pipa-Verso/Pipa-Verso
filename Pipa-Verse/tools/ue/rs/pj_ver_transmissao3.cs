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
    int n = 0; foreach (var l in g.Values) { if (n++ > 3) break;
      var cen = Vector3.zero; foreach (var i in l) cen += vs[i]; cen /= l.Count;
      int a = l[0]; float da = -1f; foreach (var i in l) { float d = (vs[i] - cen).sqrMagnitude; if (d > da) { da = d; a = i; } }
      int bb = a; float db = -1f; foreach (var i in l) { float d = (vs[i] - vs[a]).sqrMagnitude; if (d > db) { db = d; bb = i; } }
      var eixo = vs[bb] - vs[a]; float L = eixo.magnitude; eixo /= L; int nn = Mathf.Clamp(Mathf.CeilToInt(L), 1, 80);
      var soma = new Vector3[nn + 1]; var cont = new int[nn + 1];
      foreach (var i in l) { float t = Mathf.Clamp01(Vector3.Dot(vs[i] - vs[a], eixo) / L); int k = Mathf.RoundToInt(t * nn); soma[k] += vs[i]; cont[k]++; }
      var pts = new List<Vector3>(); for (int k = 0; k <= nn; k++) if (cont[k] > 0) pts.Add(soma[k] / cont[k]);
      float esp = 0f; foreach (var i in l) { float dm = float.MaxValue; for (int k = 0; k + 1 < pts.Count; k++) { var ab = pts[k+1]-pts[k]; float t = Mathf.Clamp01(Vector3.Dot(vs[i]-pts[k], ab)/Mathf.Max(ab.sqrMagnitude,1e-8f)); dm = Mathf.Min(dm, Vector3.Distance(vs[i], pts[k]+ab*t)); } esp = Mathf.Max(esp, dm); }
      float raio = 0f; for (int q = 1; q < 9 && q < l.Count; q++) raio = Mathf.Max(raio, Vector3.Distance(vs[l[0]], vs[l[q]]));
      s.Append($"[L={L:F1} pts={pts.Count} esp={esp:F2} viz8={raio:F2}] "); }
    s.Append(" | ");
  }
  return s.ToString(); } }
