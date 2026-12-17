var sb = new System.Text.StringBuilder();
void Medir(UnityEngine.GameObject go, UnityEngine.Renderer r, string nome) {
  var b = r.bounds; float pior = 0; UnityEngine.Vector3 onde = default; int n = 0;
  UnityEngine.MeshCollider mc = r.GetComponent<UnityEngine.MeshCollider>(); UnityEngine.MeshCollider tmp = null;
  if (mc == null) { tmp = r.gameObject.AddComponent<UnityEngine.MeshCollider>(); tmp.sharedMesh = r.GetComponent<UnityEngine.MeshFilter>().sharedMesh; }
  UnityEngine.Physics.SyncTransforms(); UnityEngine.MeshCollider col = mc != null ? mc : tmp;
  for (float x = b.min.x; x <= b.max.x; x += 0.1f) for (float z = b.min.z; z <= b.max.z; z += 0.1f) {
    var o = new UnityEngine.Vector3(x, b.min.y - 0.5f, z);
    if (!col.Raycast(new UnityEngine.Ray(o, UnityEngine.Vector3.up), out var hb, b.size.y + 1f)) continue;   // fundo da escada neste ponto
    n++; float chao = float.NaN;
    foreach (var h in UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(x, hb.point.y + 0.4f, z), UnityEngine.Vector3.down, 30f)) { if (h.collider.transform.IsChildOf(go.transform) || h.collider == col || h.point.y > hb.point.y + 0.12f) continue; if (float.IsNaN(chao) || h.point.y > chao) chao = h.point.y; }
    float gap = float.IsNaN(chao) ? 99 : hb.point.y - chao; if (gap > pior) { pior = gap; onde = hb.point; } }
  if (tmp != null) UnityEngine.Object.DestroyImmediate(tmp);
  sb.AppendLine(nome + " vao_max=" + (pior*100).ToString("F1") + "cm em " + onde.ToString("F2") + " pontos=" + n);
}
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("EscadasLaje").transform) Medir(t.gameObject, t.Find("alvenaria").GetComponent<UnityEngine.Renderer>(), t.name);
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("EscadasBlender").transform) if (t.gameObject.activeInHierarchy && !t.name.StartsWith("Corrimao") && t.GetComponent<UnityEngine.MeshRenderer>() != null) Medir(t.gameObject, t.GetComponent<UnityEngine.MeshRenderer>(), t.name);
return sb.ToString();
