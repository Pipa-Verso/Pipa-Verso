using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03: só leitura. Altura VISUAL (malha renderizada) no pé da Escada_1461 e no buraco do obj5, por interseção raio x triângulo de todos os renderers.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var pts = new[] { new Vector2(4, 48.5f), new Vector2(4, 49.5f), new Vector2(0.3f, 46f), new Vector2(7.7f, 46f), new Vector2(4, 47.6f), new Vector2(65.3f, 73.5f), new Vector2(58.0f, 73.5f), new Vector2(62f, 73.5f) };
  var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
  foreach (var p in pts) { var l = "(" + p.x + "," + p.y + "):";
    foreach (var r in rends) { var b = r.bounds; if (p.x < b.min.x || p.x > b.max.x || p.y < b.min.z || p.y > b.max.z || b.min.y > 4f || b.max.y < -1f) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) { l += " [" + r.name + " ilegível y" + b.min.y.ToString("F2") + ".." + b.max.y.ToString("F2") + "]"; continue; }
      var m = mf.sharedMesh; var tr = r.transform; var inv = tr.worldToLocalMatrix; var o0 = inv.MultiplyPoint3x4(new Vector3(p.x, 10f, p.y)); var d = inv.MultiplyVector(Vector3.down).normalized;
      var v = m.vertices; var tris = m.triangles; float best = float.MaxValue;
      for (int i = 0; i < tris.Length; i += 3) { var a = v[tris[i]]; var e1 = v[tris[i + 1]] - a; var e2 = v[tris[i + 2]] - a; var h = Vector3.Cross(d, e2); var det = Vector3.Dot(e1, h); if (Mathf.Abs(det) < 1e-9f) continue;
        var f = 1f / det; var s = o0 - a; var u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e1); var w = f * Vector3.Dot(d, q); if (w < 0 || u + w > 1) continue; var t = f * Vector3.Dot(e2, q); if (t > 0 && t < best) best = t; }
      if (best < float.MaxValue) { var hit = tr.localToWorldMatrix.MultiplyPoint3x4(o0 + d * best); if (hit.y < 4f) l += " [" + P(r.transform) + " y=" + hit.y.ToString("F3") + " on=" + r.enabled + "]"; } }
    o.AppendLine(l); }
  return o.ToString(); }}
