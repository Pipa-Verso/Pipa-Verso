var sb = new System.Text.StringBuilder(); int k = 0;
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("Colisao").transform) {
  var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b == null) continue; var s = UnityEngine.Vector3.Scale(b.size, t.lossyScale);
  if (s.y < 2.5f || s.y > 14f || System.Math.Min(s.x, s.z) < 3.5f || System.Math.Max(s.x, s.z) > 20f) continue;
  if (k++ % 25 != 0) continue;
  var c = t.TransformPoint(b.center);
  foreach (var fo in new[]{ t.right, -t.right, t.forward, -t.forward }) {
    float meia = System.Math.Abs(UnityEngine.Vector3.Dot(fo, t.right)) > 0.5f ? s.x/2 : s.z/2;
    var o = new UnityEngine.Vector3(c.x, c.y - s.y/2 + 1.5f, c.z) + fo * (meia + 1f);
    string r = "";
    if (UnityEngine.Physics.Raycast(o, -fo, out var h, 1.5f, 1 << 12)) r = "vis " + (1f - h.distance).ToString("F3") + " " + h.collider.name.Substring(System.Math.Max(0,h.collider.name.IndexOf("tri_")));
    else r = "sem visual";
    sb.AppendLine(t.name + " face " + fo.ToString("F0") + ": " + r);
  }
}
return sb.ToString();
