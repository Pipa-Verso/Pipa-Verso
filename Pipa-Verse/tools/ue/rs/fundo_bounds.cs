using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var cam = Camera.main; var sb = new StringBuilder(); var all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
  foreach (var v in new[] { new Vector2(0.93f, 0.88f), new Vector2(0.97f, 0.8f) }) { var ray = cam.ViewportPointToRay(v);
    var hs = all.Select(r => { float d; return (r, ok: r.bounds.IntersectRay(ray, out d), d); }).Where(x => x.ok && x.d > 25f).OrderBy(x => x.d).Take(6);
    sb.Append($"{v}: " + string.Join(" / ", hs.Select(x => $"{x.r.name} {x.d:F0}m {x.r.sharedMaterial?.shader.name}:{x.r.sharedMaterial?.name} {x.r.bounds.size.magnitude:F0}m")) + " | "); }
  sb.Append(" sky " + RenderSettings.skybox.name + " tint " + RenderSettings.skybox.GetColor("_Tint") + " expo " + RenderSettings.skybox.GetFloat("_Exposure"));
  return sb.ToString().Replace("\"", "'"); } }
