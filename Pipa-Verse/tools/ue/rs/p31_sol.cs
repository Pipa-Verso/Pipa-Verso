using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional).Select(l => l.name + " I=" + l.intensity + " cor=" + l.color);
  return string.Join(" | ", s) + " amb=" + RenderSettings.ambientMode + " " + RenderSettings.ambientSkyColor; } }
