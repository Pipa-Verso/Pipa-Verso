var xs = new System.Collections.Generic.List<string>();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("Colisao").transform) {
  var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b == null) continue; var s = UnityEngine.Vector3.Scale(b.size, t.lossyScale);
  if (s.y < 2.5f || s.y > 14f || System.Math.Min(s.x, s.z) < 3.5f || System.Math.Max(s.x, s.z) > 20f) continue;
  var c = t.TransformPoint(b.center); xs.Add(s.x.ToString("F1") + "x" + s.z.ToString("F1") + " h" + s.y.ToString("F1") + " base" + (c.y - s.y/2).ToString("F1") + " rot" + t.eulerAngles.y.ToString("F0"));
}
return string.Join(" | ", xs.GetRange(0, 60));
