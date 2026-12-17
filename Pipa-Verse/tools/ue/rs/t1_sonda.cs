using UnityEngine; using System.Linq;
public static class Script { public static string Run() { Physics.SyncTransforms(); var s = new System.Text.StringBuilder(); var cod = new System.Collections.Generic.Dictionary<string, char>(); string L = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
  for (float z = @Z1@; z >= @Z0@; z -= @S@) { for (float x = @X0@; x <= @X1@; x += @S@) { char c = '.';
      if (Physics.Raycast(new Vector3(x, 5, z), Vector3.down, out var h, 10f)) { var mr = h.collider.GetComponent<MeshRenderer>(); var mc = h.collider as MeshCollider; string mat = "?";
        if (mr && mc && mc.sharedMesh && h.triangleIndex >= 0) { int sub = 0; var m = mc.sharedMesh; for (int q = 0; q < m.subMeshCount; q++) { var st = m.GetSubMesh(q); if (h.triangleIndex * 3 >= st.indexStart && h.triangleIndex * 3 < st.indexStart + st.indexCount) sub = q; } mat = mr.sharedMaterials.Length > sub && mr.sharedMaterials[sub] ? mr.sharedMaterials[sub].name : "?"; }
        var k = h.collider.name + "|" + mat + "|" + h.point.y.ToString("F2"); if (!cod.ContainsKey(k)) cod[k] = cod.Count < 26 ? L[cod.Count] : '#'; c = cod[k]; }
      s.Append(c); } s.Append('\n'); }
  foreach (var kv in cod) s.Append(kv.Value + " = " + kv.Key + "\n"); return s.ToString(); } }
