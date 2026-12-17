var sb = new System.Text.StringBuilder();
var costas = UnityEngine.Physics.queriesHitBackfaces; UnityEngine.Physics.queriesHitBackfaces = true;
foreach (var id in new[]{1461,1462,1463,1464,1465,1466}) {
  var go = UnityEngine.GameObject.Find("EscadasBlender/Escada_" + id); var r = go.GetComponent<UnityEngine.MeshRenderer>();
  var mc = go.GetComponent<UnityEngine.MeshCollider>(); var b = r.bounds; int vazios = 0, visiveis = 0; UnityEngine.Vector3 ex = default;
  for (float x = b.min.x + 0.2f; x < b.max.x; x += 0.4f) for (float z = b.min.z + 0.2f; z < b.max.z; z += 0.4f) {
    if (!mc.Raycast(new UnityEngine.Ray(new UnityEngine.Vector3(x, b.min.y - 1, z), UnityEngine.Vector3.up), out var hb, 50)) continue;
    // ponto no meio do oco, abaixo do degrau
    float chao = b.min.y; foreach (var h in UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(x, hb.point.y - 0.05f, z), UnityEngine.Vector3.down, 30)) if (h.point.y > chao && !h.collider.transform.IsChildOf(go.transform)) chao = h.point.y;
    if (hb.point.y - chao < 0.3f) continue; vazios++;
    var p = new UnityEngine.Vector3(x, (hb.point.y + chao) * 0.5f, z);
    foreach (var d in new[]{ UnityEngine.Vector3.right, UnityEngine.Vector3.left, UnityEngine.Vector3.forward, UnityEngine.Vector3.back })
      if (!UnityEngine.Physics.Raycast(p, d, 8f)) { visiveis++; ex = p; break; }
  }
  sb.AppendLine("Escada_" + id + " pontos_ocos=" + vazios + " visiveis_de_fora=" + visiveis + (visiveis > 0 ? " ex " + ex.ToString("F1") : ""));
}
UnityEngine.Physics.queriesHitBackfaces = costas;
return sb.ToString();
