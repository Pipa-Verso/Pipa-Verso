using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10/2026: varre o chão da cidade por raio e agrupa por objeto+material (área e centro)
public static class Script { public static string Run() {
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var cont = new Dictionary<string,(int n, Vector3 s)>();
  for (float x = -300; x <= 1000; x += 2) for (float z = -200; z <= 600; z += 2) {
    if (!Physics.Raycast(new Vector3(x, 80, z), Vector3.down, out var h, 120) || h.normal.y < 0.97f) continue;
    var rr = h.collider.GetComponent<Renderer>(); string mat = "?";
    if (rr && h.collider is MeshCollider mc && mc.sharedMesh && mc.sharedMesh.isReadable && h.triangleIndex >= 0) {
      var m = mc.sharedMesh; int acc = 0;
      for (int s = 0; s < m.subMeshCount; s++) { int n = (int)m.GetSubMesh(s).indexCount / 3; if (h.triangleIndex < acc + n) { mat = s < rr.sharedMaterials.Length && rr.sharedMaterials[s] ? rr.sharedMaterials[s].name : "?"; break; } acc += n; }
    } else if (rr) mat = string.Join(",", rr.sharedMaterials.Where(q => q).Select(q => q.name));
    var k = P(h.collider.transform) + " [" + mat + "]"; var v = cont.TryGetValue(k, out var a) ? a : (n: 0, s: Vector3.zero); cont[k] = (v.n + 1, v.s + h.point);
  }
  return string.Join("\n", cont.Where(kv => kv.Value.n >= 15).OrderByDescending(kv => kv.Value.n).Select(kv => kv.Value.n * 4 + "m2 @" + (kv.Value.s / kv.Value.n).ToString("F0") + " " + kv.Key));
}}
