using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder(); var temp = new List<GameObject>();
  try {
  var nomes = new[] { "ReeloCityBairros/MalhaViaria/Calcadas", "ReeloCityBairros/MalhaViaria/Preenchimento_frestas" };
  var rc = new Dictionary<string, MeshCollider>(); var subOf = new Dictionary<string, int[]>(); var mats = new Dictionary<string, Material[]>();
  foreach (var n in nomes) { var g = GameObject.Find(n); var m = g.GetComponent<MeshFilter>().sharedMesh; var t = new GameObject("t03_tmp_rc"); t.hideFlags = HideFlags.HideAndDontSave; temp.Add(t); var c = t.AddComponent<MeshCollider>(); c.sharedMesh = m; rc[n] = c;
    var tris = m.triangles; var so = new int[tris.Length / 3]; for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); for (int k = d.indexStart / 3; k < (d.indexStart + d.indexCount) / 3; k++) so[k] = s; } subOf[n] = so; mats[n] = g.GetComponent<MeshRenderer>().sharedMaterials;
    o.AppendLine(n + " uv2? " + (m.uv2 != null && m.uv2.Length > 0) + " tangents " + (m.tangents.Length > 0) + " colors " + (m.colors.Length > 0)); }
  Physics.SyncTransforms();
  int furoCol = 0, furoRen = 0, ambos = 0; var amostra = new List<string>();
  var porMat = new Dictionary<string, List<(Vector3 p, Vector2 uv, Vector3 nrm)>>();
  for (int i = 0; i < 650; i++) for (int j = 0; j < 70; j++) { float x = 57.5f + i * 0.02f, z = 72.9f + j * 0.02f; var r = new Ray(new Vector3(x, 3, z), Vector3.down);
    bool col = false; foreach (var h in Physics.RaycastAll(r, 5, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (h.collider.name.StartsWith("inst24")) continue; col = h.collider.name != "Chao_grama_cidade" && h.point.y > 0.1f; break; }
    bool ren = false; float best = 99; string bm = ""; RaycastHit bh = default;
    foreach (var kv in rc) if (kv.Value.Raycast(r, out var h2, 5) && h2.distance < best) { best = h2.distance; bh = h2; bm = kv.Key + "|" + mats[kv.Key][subOf[kv.Key][h2.triangleIndex]].name; ren = h2.point.y > 0.1f; }
    if (!col) furoCol++; if (!ren) furoRen++; if (!col && !ren) ambos++;
    if (ren && (i % 25 == 0) && (j % 10 == 0)) { if (!porMat.ContainsKey(bm)) porMat[bm] = new List<(Vector3, Vector2, Vector3)>(); porMat[bm].Add((bh.point, bh.textureCoord, bh.normal)); } }
  o.AppendLine("furos: colisor=" + furoCol + " render=" + furoRen + " ambos=" + ambos + " (grade 2 cm)");
  foreach (var kv in porMat) { o.AppendLine("== " + kv.Key + " n=" + kv.Value.Count); foreach (var s in kv.Value.Take(10)) o.AppendLine("  p=" + s.p.ToString("F3") + " uv=" + s.uv.ToString("F4") + " n=" + s.nrm.ToString("F2"));
    // ajuste linear uv = A*x + B*z + C
    var L = kv.Value; if (L.Count >= 3) { double[,] M = new double[3,3]; double[] bu = new double[3], bv = new double[3]; foreach (var s in L) { var f = new double[] { s.p.x, s.p.z, 1 }; for (int a = 0; a < 3; a++) { for (int b = 0; b < 3; b++) M[a,b] += f[a]*f[b]; bu[a] += f[a]*s.uv.x; bv[a] += f[a]*s.uv.y; } }
      double[] Sol(double[,] A, double[] y) { var a = (double[,])A.Clone(); var bb = (double[])y.Clone(); for (int c = 0; c < 3; c++) { int p = c; for (int r2 = c+1; r2 < 3; r2++) if (System.Math.Abs(a[r2,c]) > System.Math.Abs(a[p,c])) p = r2; for (int k = 0; k < 3; k++) { var t = a[c,k]; a[c,k] = a[p,k]; a[p,k] = t; } { var t = bb[c]; bb[c] = bb[p]; bb[p] = t; } for (int r2 = 0; r2 < 3; r2++) if (r2 != c) { var f2 = a[r2,c]/a[c,c]; for (int k = 0; k < 3; k++) a[r2,k] -= f2*a[c,k]; bb[r2] -= f2*bb[c]; } } return new[] { bb[0]/a[0,0], bb[1]/a[1,1], bb[2]/a[2,2] }; }
      var su = Sol(M, bu); var sv = Sol(M, bv); double eu = 0, ev = 0; foreach (var s in L) { eu = System.Math.Max(eu, System.Math.Abs(su[0]*s.p.x + su[1]*s.p.z + su[2] - s.uv.x)); ev = System.Math.Max(ev, System.Math.Abs(sv[0]*s.p.x + sv[1]*s.p.z + sv[2] - s.uv.y)); }
      o.AppendLine("  u = " + su[0].ToString("F5") + "x + " + su[1].ToString("F5") + "z + " + su[2].ToString("F4") + " (erro máx " + eu.ToString("F5") + ")  v = " + sv[0].ToString("F5") + "x + " + sv[1].ToString("F5") + "z + " + sv[2].ToString("F4") + " (erro máx " + ev.ToString("F5") + ")"); } }
  } finally { foreach (var t in temp) Object.DestroyImmediate(t); }
  return o.ToString(); }}
