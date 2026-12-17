// 21/10/2026 T26: só leitura — acha pedaços de calçada em cunha (ângulo agudo) nos topos de calçada
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static int[] P; static int F(int x) { while (P[x] != x) { P[x] = P[P[x]]; x = P[x]; } return x; }
  public static string Run() {
    var I = System.Globalization.CultureInfo.InvariantCulture; var sb = new StringBuilder(); int tot = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var mats = r.sharedMaterials;
      if (!mats.Any(m => m && m.name.ToLower().Contains("calc"))) continue;
      var m = mf.sharedMesh; var V = m.vertices; var M = r.transform.localToWorldMatrix; var W = V.Select(v => M.MultiplyPoint3x4(v)).ToArray();
      string path = r.name; var tp = r.transform.parent; while (tp) { path = tp.name + "/" + path; tp = tp.parent; }
      for (int s = 0; s < m.subMeshCount && s < mats.Length; s++) {
        if (!mats[s] || !mats[s].name.ToLower().Contains("calc")) continue;
        var tr = m.GetTriangles(s); var ids = new Dictionary<long, int>(); var tris = new List<int[]>(); var pos = new List<Vector3>();
        int Id(Vector3 p) { long k = ((long)Mathf.RoundToInt(p.x * 200) + 4000000) * 8000000L + ((long)Mathf.RoundToInt(p.z * 200) + 4000000); if (!ids.TryGetValue(k, out var i)) { i = pos.Count; ids[k] = i; pos.Add(p); } return i; }
        for (int i = 0; i < tr.Length; i += 3) { var a = W[tr[i]]; var b = W[tr[i+1]]; var c = W[tr[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f || Mathf.Abs(n.normalized.y) < 0.85f) continue; tris.Add(new[] { Id(a), Id(b), Id(c) }); }
        P = Enumerable.Range(0, pos.Count).ToArray(); foreach (var t in tris) { P[F(t[0])] = F(t[1]); P[F(t[1])] = F(t[2]); }
        var ed = new Dictionary<(int, int), int>(); foreach (var t in tris) for (int k = 0; k < 3; k++) { int a = t[k], b = t[(k+1)%3]; var key = a < b ? (a, b) : (b, a); ed[key] = ed.TryGetValue(key, out var z) ? z + 1 : 1; }
        var comp = new Dictionary<int, (float area, Vector3 min, Vector3 max, int nt)>();
        foreach (var t in tris) { int c = F(t[0]); var a = pos[t[0]]; var b = pos[t[1]]; var cc = pos[t[2]]; float ar = Mathf.Abs(Vector3.Cross(b - a, cc - a).y) / 2;
          comp.TryGetValue(c, out var e); if (e.nt == 0) { e.min = a; e.max = a; } e.area += ar; e.nt++; foreach (var p in new[] { a, b, cc }) { e.min = Vector3.Min(e.min, p); e.max = Vector3.Max(e.max, p); } comp[c] = e; }
        // cantos agudos na borda
        var viz = new Dictionary<int, List<int>>(); foreach (var kv in ed) if (kv.Value == 1) { var (a, b) = kv.Key; if (!viz.ContainsKey(a)) viz[a] = new List<int>(); if (!viz.ContainsKey(b)) viz[b] = new List<int>(); viz[a].Add(b); viz[b].Add(a); }
        var agudo = new Dictionary<int, (float ang, int n, Vector3 p)>();
        foreach (var kv in viz) { if (kv.Value.Count != 2) continue; var p = pos[kv.Key]; var u = pos[kv.Value[0]] - p; var w = pos[kv.Value[1]] - p; u.y = 0; w.y = 0; if (u.magnitude < 1.5f || w.magnitude < 1.5f) continue;
          float ang = Vector3.Angle(u, w); if (ang > 25) continue; int c = F(kv.Key); agudo.TryGetValue(c, out var e); if (e.n == 0 || ang < e.ang) { e.ang = ang; e.p = p; } e.n++; agudo[c] = e; }
        foreach (var kv in agudo) { var e = comp[kv.Key]; tot++;
          sb.AppendLine($"{path}\t{mats[s].name}\tang={kv.Value.ang.ToString("F1", I)}\tncantos={kv.Value.n}\tponta={kv.Value.p.x.ToString("F1", I)},{kv.Value.p.y.ToString("F2", I)},{kv.Value.p.z.ToString("F1", I)}\tarea={e.area.ToString("F1", I)}\tcaixa={e.min.x.ToString("F1", I)},{e.min.z.ToString("F1", I)}..{e.max.x.ToString("F1", I)},{e.max.z.ToString("F1", I)}\tnt={e.nt}"); }
      } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T26_calcadas_malfeitas/cunhas.tsv", sb.ToString());
    return "cunhas=" + tot;
  } }
