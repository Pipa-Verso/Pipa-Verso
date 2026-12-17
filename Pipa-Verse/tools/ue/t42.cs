var sb = new System.Text.StringBuilder();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("EscadasLaje").transform) {
  var b = t.Find("alvenaria").GetComponent<UnityEngine.Renderer>().bounds; var alvo = b.center; int k = 0;
  foreach (var ang in new[]{ 0f, 60f, 120f, 180f, 240f, 300f }) {
    var dir = UnityEngine.Quaternion.Euler(0, ang, 0) * UnityEngine.Vector3.forward;
    var pos = alvo + dir * (b.extents.magnitude + 3.5f); pos.y = b.min.y + 0.8f;
    if (UnityEngine.Physics.CheckSphere(pos, 0.25f)) continue;
    if (UnityEngine.Physics.Linecast(pos, alvo, out var h) && !h.collider.transform.IsChildOf(t) && (h.point - alvo).magnitude > 1.2f) continue;
    Foto("v_" + t.name + "_" + k, pos, new UnityEngine.Vector3(alvo.x, b.min.y + 1.2f, alvo.z), 640, 480, 65f); k++; if (k >= 2) break;
  }
  sb.Append(t.name + ":" + k + " ");
}
return sb.ToString();
