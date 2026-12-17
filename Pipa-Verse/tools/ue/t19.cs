var go = new UnityEngine.GameObject("c"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.transform.position = new UnityEngine.Vector3(0, 1.5f, 95); cam.transform.LookAt(new UnityEngine.Vector3(0, 0, 105)); cam.fieldOfView = 55; cam.aspect = 1.6f;
var sb = new System.Text.StringBuilder();
foreach (int row in new[]{176,178,180,181,182,184,186}) {
  var ray = cam.ViewportPointToRay(new UnityEngine.Vector3(0.5f, 1f - row / 400f, 0));
  var hits = UnityEngine.Physics.RaycastAll(ray, 500f, ~0, UnityEngine.QueryTriggerInteraction.Collide);
  System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
  sb.Append("row " + row + ": "); foreach (var h in hits) sb.Append(h.collider.name + " z=" + h.point.z.ToString("F2") + " y=" + h.point.y.ToString("F3") + " | "); sb.AppendLine();
}
UnityEngine.Object.DestroyImmediate(go); return sb.ToString();
