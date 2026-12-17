// ARG "px;py|px;py": raio da câmera (pixel da foto 1920x1080, y de cima) contra os TRIÂNGULOS desenhados da LN_R1_Q2_4_LOD0: 1º acerto (sub, normal, vértices)
using UnityEngine; using System.Linq; using System.Text; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var cam = Camera.main; var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name == "LN_R1_Q2_4_LOD0");
  var m = go.GetComponent<MeshFilter>().sharedMesh; var W = go.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var sb = new StringBuilder();
  foreach (var s in "@ARG@".Split('|')) { var a = s.Split(';'); float px = float.Parse(a[0], ci) * Screen.width / 1920f, py = Screen.height - float.Parse(a[1], ci) * Screen.height / 1080f; var ray = cam.ScreenPointToRay(new Vector3(px, py, 0));
    float best = 1e9f; string res = "nada";
    for (int k = 0; k < m.subMeshCount; k++) { var t = m.GetTriangles(k); for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var C = v[t[i+2]];
      var e1 = B - A; var e2 = C - A; var p = Vector3.Cross(ray.direction, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-9f) continue; float inv = 1 / det; var tv = ray.origin - A; float u = Vector3.Dot(tv, p) * inv; if (u < 0 || u > 1) continue;
      var q = Vector3.Cross(tv, e1); float w = Vector3.Dot(ray.direction, q) * inv; if (w < 0 || u + w > 1) continue; float d = Vector3.Dot(e2, q) * inv; if (d <= 0 || d >= best) continue;
      best = d; var n = Vector3.Cross(e1, e2).normalized; res = $"sub{k} tri{i/3} d{d:F2} hit{ray.GetPoint(d):F2} n{n:F2} [{A:F2} {B:F2} {C:F2}]"; } }
    sb.Append($"({a[0]},{a[1]}): {res} || "); }
  return sb.ToString(); } }
