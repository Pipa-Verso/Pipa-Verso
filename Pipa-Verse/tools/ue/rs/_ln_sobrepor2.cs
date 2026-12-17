// só leitura: superfícies da Laje Nova (fora da MalhaViaria) que ficam a < 4 cm de altura do topo da MalhaViaria no mesmo ponto
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var cid = GameObject.Find("ReeloCityBairros").transform; var raiz = cid.Find("MalhaViaria");
  var tris = new List<(Vector3 a, Vector3 b, Vector3 c, string n)>(); var grade = new Dictionary<(int, int), List<int>>();
  foreach (Transform t in raiz) { var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); if (!mf || !mr) continue; var m = mf.sharedMesh; var V = m.vertices;
    for (int s = 0; s < m.subMeshCount - 1; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = t.TransformPoint(V[tr[i]]); var b = t.TransformPoint(V[tr[i + 1]]); var c = t.TransformPoint(V[tr[i + 2]]);
      if (a.x < -200 || a.x > 180 || a.z < 190 || a.z > 460) continue; int id = tris.Count; tris.Add((a, b, c, t.name));
      for (int gx = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / 4); gx <= Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / 4); gx++) for (int gz = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / 4); gz <= Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / 4); gz++) { if (!grade.TryGetValue((gx, gz), out var l)) grade[(gx, gz)] = l = new List<int>(); l.Add(id); } } } }
  float? Altura(Vector3 p, out string n) { n = null; if (!grade.TryGetValue((Mathf.FloorToInt(p.x / 4), Mathf.FloorToInt(p.z / 4)), out var l)) return null;
    foreach (var i in l) { var (a, b, c, nm) = tris[i]; var v0 = new Vector2(b.x - a.x, b.z - a.z); var v1 = new Vector2(c.x - a.x, c.z - a.z); var v2 = new Vector2(p.x - a.x, p.z - a.z); float den = v0.x * v1.y - v1.x * v0.y; if (Mathf.Abs(den) < 1e-6f) continue;
      float u = (v2.x * v1.y - v1.x * v2.y) / den, w = (v0.x * v2.y - v2.x * v0.y) / den; if (u < 0 || w < 0 || u + w > 1) continue; n = nm; return a.y + u * (b.y - a.y) + w * (c.y - a.y); } return null; }
  var cont = new Dictionary<string, int>(); var tot = new Dictionary<string, int>();
  foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    if (mr.transform.IsChildOf(raiz)) continue; var bb = mr.bounds; if (bb.max.x < -200 || bb.min.x > 180 || bb.max.z < 190 || bb.min.z > 460) continue;
    var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var m = mf.sharedMesh; var V = m.vertices; var N = m.normals; var tr = m.triangles;
    string nome = (mr.transform.parent ? mr.transform.parent.name + "/" : "") + mr.name;
    for (int i = 0; i < tr.Length; i += 3 * Mathf.Max(1, tr.Length / 3 / 3000)) {
      var a = mr.transform.TransformPoint(V[tr[i]]); var b = mr.transform.TransformPoint(V[tr[i + 1]]); var c = mr.transform.TransformPoint(V[tr[i + 2]]);
      var nrm = Vector3.Cross(b - a, c - a).normalized; if (Mathf.Abs(nrm.y) < 0.9f) continue; var p = (a + b + c) / 3f;
      var h = Altura(p, out var nm); if (h == null) continue; var k = nome + " x " + nm; tot[k] = tot.TryGetValue(k, out var q) ? q + 1 : 1;
      if (Mathf.Abs(p.y - h.Value) < 0.04f) cont[k] = cont.TryGetValue(k, out var n2) ? n2 + 1 : 1;
    }
  }
  return string.Join("\n", cont.OrderByDescending(k => k.Value).Take(30).Select(k => k.Key + " " + k.Value + "/" + tot[k.Key])); } }
