using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10/2026: acha o piso escuro do print do Eduardo (praça retangular com banco, perto de escadaria com pichação)
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var alvos = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.Contains("Pichacao")).ToList();
  foreach (var a in alvos) {
    var c = a.position; var cont = new Dictionary<string,int>();
    for (float x = -40; x <= 40; x += 2) for (float z = -40; z <= 40; z += 2)
      if (Physics.Raycast(new Vector3(c.x + x, c.y + 40, c.z + z), Vector3.down, out var h, 80)) {
        var rr = h.collider.GetComponent<Renderer>(); string mat = "";
        if (rr is MeshRenderer && h.collider is MeshCollider mc && mc.sharedMesh && mc.sharedMesh.isReadable) {
          int tri = h.triangleIndex; var m = mc.sharedMesh; int acc = 0;
          for (int s = 0; s < m.subMeshCount; s++) { int n = (int)m.GetSubMesh(s).indexCount / 3; if (tri < acc + n) { mat = s < rr.sharedMaterials.Length && rr.sharedMaterials[s] ? rr.sharedMaterials[s].name : "?"; break; } acc += n; }
        } else if (rr) mat = string.Join(",", rr.sharedMaterials.Where(m => m).Select(m => m.name));
        var k = P(h.collider.transform) + " [" + mat + "]"; cont[k] = cont.TryGetValue(k, out var v) ? v + 1 : 1; }
    o.AppendLine("== " + P(a) + " @" + c.ToString("F0"));
    foreach (var kv in cont.OrderByDescending(x => x.Value).Take(8)) o.AppendLine("  " + kv.Value + " " + kv.Key);
  }
  return o.ToString();
}}
