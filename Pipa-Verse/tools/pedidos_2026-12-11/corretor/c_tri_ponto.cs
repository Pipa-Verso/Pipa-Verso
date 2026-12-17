// ARG "x;z|x;z": triângulos da LN_R1_Q2_4_LOD0 que cobrem o ponto (em xz): submalha e y no ponto
using UnityEngine; using System.Linq; using System.Text; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name == "LN_R1_Q2_4_LOD0");
  var m = go.GetComponent<MeshFilter>().sharedMesh; var W = go.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var sb = new StringBuilder();
  foreach (var s in "@ARG@".Split('|')) { var a = s.Split(';'); float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci); sb.Append($"({x},{z}): ");
    for (int k = 0; k < m.subMeshCount; k++) { var t = m.GetTriangles(k); for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var C = v[t[i+2]];
      float d = (B.z - C.z) * (A.x - C.x) + (C.x - B.x) * (A.z - C.z); if (Mathf.Abs(d) < 1e-7f) continue; float l1 = ((B.z - C.z) * (x - C.x) + (C.x - B.x) * (z - C.z)) / d, l2 = ((C.z - A.z) * (x - C.x) + (A.x - C.x) * (z - C.z)) / d, l3 = 1 - l1 - l2;
      if (l1 < 0 || l2 < 0 || l3 < 0) continue; float y = l1 * A.y + l2 * B.y + l3 * C.y; var n = Vector3.Cross(B - A, C - A).normalized; sb.Append($"s{k} y{y:F2} n{n.y:F2}; "); } } sb.Append(" | "); }
  return sb.ToString(); } }
