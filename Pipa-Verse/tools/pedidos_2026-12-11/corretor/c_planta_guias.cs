// Pedido 11/12 item 9 (investigação): grava em ARG (arquivo) as arestas de cima (y > 0,1) das paredes de guia na curva da img07 (x 260–295, z 458–495):
// V = guia velha (MalhaViaria/Calcadas sub 4), Q = guia (Meio_fio) e T = topo de cada Calcada_quadra_*. Uma linha por aresta: tipo x1 z1 x2 z2.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder(); int nV = 0, nQ = 0;
  void Tri(string tipo, Vector3 A, Vector3 B, Vector3 C, bool soParede) { var c = (A + B + C) / 3f; if (c.x < 260 || c.x > 295 || c.z < 458 || c.z > 495) return; var n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-12f) return; n.Normalize();
    if (soParede && Mathf.Abs(n.y) > 0.3f) return; if (!soParede && n.y < 0.9f) return;
    var P = new[]{ A, B, C }; for (int e = 0; e < 3; e++) { var a = P[e]; var b = P[(e + 1) % 3]; if (soParede && (a.y < 0.1f || b.y < 0.1f)) continue;
      sb.AppendLine(string.Format(ci, "{0} {1:F3} {2:F3} {3:F3} {4:F3}", tipo, a.x, a.z, b.x, b.z)); } if (tipo == "V") nV++; else nQ++; }
  var mv = GameObject.Find("MalhaViaria/Calcadas"); var mm = mv.GetComponent<MeshFilter>().sharedMesh; var W = mv.transform.localToWorldMatrix; var v = mm.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var t = mm.GetTriangles(4);
  for (int i = 0; i < t.Length; i += 3) Tri("V", v[t[i]], v[t[i+1]], v[t[i+2]], true);
  foreach (Transform q in GameObject.Find("ReeloCityBairros/Bairro_Centro").transform) { if (!q.name.StartsWith("Calcada_quadra_")) continue; var mf = q.GetComponent<MeshFilter>(); var mr = q.GetComponent<MeshRenderer>(); if (!mf || !mr) continue;
    var m = mf.sharedMesh; var Wq = q.localToWorldMatrix; var vq = m.vertices.Select(p => Wq.MultiplyPoint3x4(p)).ToArray();
    for (int s = 0; s < m.subMeshCount; s++) { bool guia = s < mr.sharedMaterials.Length && mr.sharedMaterials[s] && mr.sharedMaterials[s].name.StartsWith("Meio_fio"); var tq = m.GetTriangles(s);
      for (int i = 0; i < tq.Length; i += 3) Tri(guia ? "Q" : "T", vq[tq[i]], vq[tq[i+1]], vq[tq[i+2]], guia); } }
  System.IO.File.WriteAllText("@ARG@", sb.ToString()); return $"velha {nV} faces, quadras {nQ} faces"; } }
