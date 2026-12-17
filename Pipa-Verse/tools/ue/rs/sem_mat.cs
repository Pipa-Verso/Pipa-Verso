using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Semaforo_Foco")).ToArray();
  int acesos = rs.Count(r => r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Foco_aceso"));
  var r0 = rs[0]; var props = string.Join(",", Enumerable.Range(0, r0.sharedMaterial.shader.GetPropertyCount()).Select(i => r0.sharedMaterial.shader.GetPropertyName(i)).Where(n => n.ToLower().Contains("emis") || n.ToLower().Contains("color")));
  return $"focos {rs.Length}, acesos {acesos} (esperado 1 por semáforo = {rs.Length / 3}); exemplo {r0?.name} shader {r0?.sharedMaterial.shader.name} props {props} keywords {string.Join(",", r0.sharedMaterial.shaderKeywords)} mat {r0.sharedMaterial.name}";
} }
