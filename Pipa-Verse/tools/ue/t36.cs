var sb = new System.Text.StringBuilder();
void Medir(UnityEngine.GameObject go, string nome) {
  var rs = go.GetComponentsInChildren<UnityEngine.MeshRenderer>(); if (rs.Length == 0) return;
  float pior = 0; UnityEngine.Vector3 onde = default; int n = 0;
  foreach (var r in rs) { if (r.name == "ferro" || r.name.StartsWith("Corrimao")) continue;
    var mf = r.GetComponent<UnityEngine.MeshFilter>(); var v = mf.sharedMesh.vertices; var M = r.transform.localToWorldMatrix;
    float ymin = float.MaxValue; foreach (var p in v) ymin = System.Math.Min(ymin, M.MultiplyPoint3x4(p).y);
    for (int i = 0; i < v.Length; i += 3) { var w = M.MultiplyPoint3x4(v[i]); if (w.y > ymin + 0.02f) continue; n++;
      float chao = float.NaN; foreach (var h in UnityEngine.Physics.RaycastAll(w + UnityEngine.Vector3.up * 0.3f, UnityEngine.Vector3.down, 30f)) { if (h.collider.transform.IsChildOf(go.transform)) continue; if (float.IsNaN(chao) || h.point.y > chao) chao = h.point.y; }
      if (float.IsNaN(chao)) chao = -99; float gap = w.y - chao; if (gap > pior) { pior = gap; onde = w; } } }
  sb.AppendLine(nome + " vao_max=" + (pior*100).ToString("F1") + "cm em " + onde.ToString("F2") + " amostras=" + n);
}
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("EscadasLaje").transform) Medir(t.gameObject, t.name);
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("EscadasBlender").transform) if (t.gameObject.activeInHierarchy && !t.name.StartsWith("Corrimao")) Medir(t.gameObject, t.name);
return sb.ToString();
