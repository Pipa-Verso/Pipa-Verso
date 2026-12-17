using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
 public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var (n, b) in new[] { ("canto NO capa", new Bounds(new Vector3(21.95f, 4.29f, 24.05f), new Vector3(0.35f, 0.06f, 0.35f))), ("parede ao norte", new Bounds(new Vector3(26f, 3.7f, 24.6f), new Vector3(6f, 1.2f, 0.9f))), ("canto NE capa", new Bounds(new Vector3(52.05f, 4.29f, 24.05f), new Vector3(0.35f, 0.06f, 0.35f))), ("canto SO capa", new Bounds(new Vector3(21.95f, 4.29f, -8.05f), new Vector3(0.35f, 0.06f, 0.35f))) }) {
   sb.AppendLine(n + ":");
   foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.Intersects(b))) {
     var mf = r.GetComponent<MeshFilter>(); sb.AppendLine($"   {P(r.transform)} bounds {r.bounds.min:F2}..{r.bounds.max:F2} col={(r.GetComponent<Collider>() != null)} mats={string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name))}"); } }
  return sb.ToString(); } }
