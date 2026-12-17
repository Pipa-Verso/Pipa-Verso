using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var cam = Camera.main; var sb = new StringBuilder();
  foreach (var v in new[] { new Vector2(0.93f, 0.9f), new Vector2(0.97f, 0.85f), new Vector2(0.88f, 0.94f), new Vector2(0.99f, 0.95f) }) {
    var ray = cam.ViewportPointToRay(v); var hits = Physics.RaycastAll(ray, 3000f).OrderBy(h => h.distance).Take(2);
    sb.Append($"{v}: " + string.Join(" / ", hits.Select(h => { var r = h.collider.GetComponentInParent<Renderer>() ?? h.collider.GetComponent<Renderer>(); return $"{h.collider.name} {h.distance:F0}m {(r ? r.sharedMaterial.shader.name + ":" + r.sharedMaterial.name : "-")}"; })) + " | "); }
  // renderers não iluminados (Unlit/Particles/sprites) grandes ou distantes
  var un = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.sharedMaterial && !r.sharedMaterial.shader.name.Contains("Universal Render Pipeline/Lit") && !r.sharedMaterial.shader.name.Contains("Mega") && !r.sharedMaterial.shader.name.Contains("glTF") && !r.sharedMaterial.shader.name.Contains("TerrenoMistura"))
    .GroupBy(r => r.sharedMaterial.shader.name).Select(g => g.Key + " x" + g.Count() + " (" + g.First().name + ")");
  sb.Append(" OUTROS SHADERS: " + string.Join(", ", un));
  return sb.ToString().Replace("\"", "'"); } }
