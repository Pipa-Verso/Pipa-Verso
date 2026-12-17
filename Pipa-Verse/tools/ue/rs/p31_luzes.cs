using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var cam = Camera.main; var p = cam != null ? cam.transform.position : Vector3.zero;
  var ls = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.gameObject.activeInHierarchy && l.type != LightType.Directional).OrderBy(l => Vector3.Distance(l.transform.position, p)).ToArray();
  var s = "cam " + p + " luzes ativas " + ls.Length + "\n";
  foreach (var l in ls.Take(12)) s += l.name + " " + l.type + " d=" + Vector3.Distance(l.transform.position, p).ToString("0") + " I=" + l.intensity.ToString("0.00") + " R=" + l.range.ToString("0") + " sh=" + l.shadows + " pos=" + l.transform.position + "\n";
  var dl = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional && l.enabled).Select(l => l.name + " I=" + l.intensity.ToString("0.000"));
  s += "dir: " + string.Join(", ", dl) + " amb=" + RenderSettings.ambientIntensity + " " + RenderSettings.ambientLight;
  return s; } }
