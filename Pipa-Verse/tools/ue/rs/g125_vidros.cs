// 18/10/2026: quais malhas visíveis (com ou sem colisor) têm vértices no retângulo do cartaz na frente da G125.
using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  var s = new StringBuilder();
  foreach (var cx in new[] { -26f, -27.5f }) {
    var min = new Vector3(cx - 0.26f, 1.05f, 54.5f); var max = new Vector3(cx + 0.26f, 1.75f, 55.0f);
    s.Append($"x{cx}: ");
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) {
      var r = mf.GetComponent<Renderer>(); if (r == null || !r.enabled || !mf.gameObject.activeInHierarchy || mf.sharedMesh == null) continue;
      var b = r.bounds; if (b.max.x < min.x || b.min.x > max.x || b.max.y < min.y || b.min.y > max.y || b.max.z < min.z || b.min.z > max.z) continue;
      if (!mf.sharedMesh.isReadable) { s.Append(mf.name + "(sem leitura) "); continue; }
      int n = 0; float zm = -99; var m = mf.transform.localToWorldMatrix;
      foreach (var v in mf.sharedMesh.vertices) { var w = m.MultiplyPoint3x4(v); if (w.x > min.x && w.x < max.x && w.y > min.y && w.y < max.y && w.z > min.z && w.z < max.z) { n++; zm = Mathf.Max(zm, w.z); } }
      if (n > 0) s.Append($"{mf.name}:{n} zmax {zm:F3}; ");
    }
    s.Append(" || ");
  }
  return s.ToString(); } }
