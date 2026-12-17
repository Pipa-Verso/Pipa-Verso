var sb = new System.Text.StringBuilder();
foreach (var p in new[]{ new UnityEngine.Vector3(0,2,65), new UnityEngine.Vector3(10,2,57), new UnityEngine.Vector3(10,2,73), new UnityEngine.Vector3(3,5,33), new UnityEngine.Vector3(37,5,8), new UnityEngine.Vector3(-26,8,-26), new UnityEngine.Vector3(0,2,90) }) {
  var hits = UnityEngine.Physics.RaycastAll(p, UnityEngine.Vector3.down, 10f, ~0, UnityEngine.QueryTriggerInteraction.Ignore);
  System.Array.Sort(hits, (a,b)=>a.distance.CompareTo(b.distance));
  sb.Append(p + ": "); foreach (var h in hits) sb.Append(h.collider.name + "[" + h.collider.GetType().Name + " L" + h.collider.gameObject.layer + "] y=" + h.point.y.ToString("F3") + "; "); sb.AppendLine();
}
return sb.ToString();
