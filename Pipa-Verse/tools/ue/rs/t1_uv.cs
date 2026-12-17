// T1 só leitura: ajusta UV = a*x + b*z + c (vértices de cima) por submalha dos objetos de calçada; mostra escala dos materiais
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var nomes = new[] { "ReeloCityBairros/MalhaViaria/Calcadas", "ReeloCityBairros/Bairro_Arena/Calcada_externa.001", "ReeloCityBairros/Bairro_Arena/Calcada_interna.001", "ReeloCityBairros/MalhaViaria/Preenchimento_frestas", "ReeloCityBairros/Bairro_Praca/Quarteirao_08", "ReeloCityBairros/Bairro_Centro/Calcada_quadra_16", "ReeloCityBairros/Bairro_Parque/Calcada_saida_E6", "ReeloCityBairros/MalhaViaria/Quadras_novas_lotes", "ReeloCityBairros/MalhaViaria/Asfalto" };
  var s = new System.Text.StringBuilder();
  foreach (var n in nomes) { var go = GameObject.Find(n); if (!go) { s.Append("SEM " + n + "\n"); continue; }
    var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; var V = m.vertices; var U = m.uv; var M = go.transform.localToWorldMatrix;
    s.Append(n.Split('/').Last() + $" v={V.Length} uv={U.Length} sub={m.subMeshCount} readable={m.isReadable}\n");
    for (int q = 0; q < m.subMeshCount && q < 8; q++) { var tr = m.GetTriangles(q); var idx = new HashSet<int>(); for (int i = 0; i < tr.Length; i += 3) { var a = V[tr[i]]; var b = V[tr[i + 1]]; var c = V[tr[i + 2]]; var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude > 1e-10 && nn.normalized.y > 0.85f) { idx.Add(tr[i]); idx.Add(tr[i + 1]); idx.Add(tr[i + 2]); } if (idx.Count > 3000) break; }
      var mat = mr.sharedMaterials[q]; string ms = mat ? mat.name + " tile=" + mat.GetTextureScale("_BaseMap") : "null";
      if (U.Length != V.Length || idx.Count < 3) { s.Append($"  [{q}] {ms} n={idx.Count} sem UV\n"); continue; }
      // mínimos quadrados 3x3
      double[,] A = new double[3, 3]; double[] bu = new double[3], bv = new double[3];
      foreach (var i in idx) { var p = M.MultiplyPoint3x4(V[i]); double[] r = { p.x, p.z, 1 }; for (int a = 0; a < 3; a++) { for (int b = 0; b < 3; b++) A[a, b] += r[a] * r[b]; bu[a] += r[a] * U[i].x; bv[a] += r[a] * U[i].y; } }
      double[] Sol(double[] bb) { var a = (double[,])A.Clone(); var x = (double[])bb.Clone(); for (int c = 0; c < 3; c++) { int p = c; for (int r = c + 1; r < 3; r++) if (System.Math.Abs(a[r, c]) > System.Math.Abs(a[p, c])) p = r; for (int k = 0; k < 3; k++) { var t = a[c, k]; a[c, k] = a[p, k]; a[p, k] = t; } { var t = x[c]; x[c] = x[p]; x[p] = t; }
          for (int r = 0; r < 3; r++) if (r != c) { var f = a[r, c] / a[c, c]; for (int k = 0; k < 3; k++) a[r, k] -= f * a[c, k]; x[r] -= f * x[c]; } } return new[] { x[0] / a[0, 0], x[1] / a[1, 1], x[2] / a[2, 2] }; }
      var su = Sol(bu); var sv = Sol(bv); double eu = 0; foreach (var i in idx) { var p = M.MultiplyPoint3x4(V[i]); eu = System.Math.Max(eu, System.Math.Abs(su[0] * p.x + su[1] * p.z + su[2] - U[i].x)); }
      s.Append($"  [{q}] {ms} n={idx.Count} u={su[0]:F4}x+{su[1]:F4}z+{su[2]:F3} v={sv[0]:F4}x+{sv[1]:F4}z+{sv[2]:F3} erro_u={eu:F3}\n"); } }
  return s.ToString(); } }
