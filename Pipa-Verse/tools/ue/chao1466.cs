var sb = new System.Text.StringBuilder();
var esc = UnityEngine.GameObject.Find("EscadasBlender")?.transform.Find("Escada_1466");
sb.Append("escada=" + (esc != null) + " colisores=");
if (esc) foreach (var c in esc.GetComponents<UnityEngine.Collider>()) sb.Append(c.GetType().Name + "(" + (c as UnityEngine.MeshCollider)?.sharedMesh?.name + ") ");
foreach (float s in new float[] { 0.0f, 0.3f, 0.5f, 0.7f })
{
    var p = new UnityEngine.Vector3(1.0f, 12f, -73.2328f - s);
    var hits = UnityEngine.Physics.RaycastAll(p, UnityEngine.Vector3.down, 6f);
    System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
    sb.Append(" | s=" + s + ": ");
    foreach (var h in hits) sb.Append(h.collider.name + "@" + h.point.y.ToString("F2") + " ");
}
return sb.ToString();
