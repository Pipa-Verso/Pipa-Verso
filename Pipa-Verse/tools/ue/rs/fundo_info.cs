using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.sharedMaterial != null && (r.bounds.size.magnitude > 120f || r.sharedMaterial.shader.name.ToLower().Contains("unlit")))
    .Select(r => $"{r.name}[{r.sharedMaterial.shader.name}:{r.sharedMaterial.name} {r.bounds.size.magnitude:F0}m]").Distinct().Take(40);
  return string.Join(" | ", rs).Replace("\"", "'"); } }
