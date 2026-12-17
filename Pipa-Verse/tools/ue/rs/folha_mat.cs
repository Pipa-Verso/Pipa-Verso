using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  var mats = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).SelectMany(r => r.sharedMaterials).Where(m => m && m.name.Contains("Folhas")).Distinct().Take(3);
  foreach (var m in mats) { sb.Append($"[{m.name} {m.shader.name} kw {string.Join(",", m.shaderKeywords)}] ");
    for (int i = 0; i < m.shader.GetPropertyCount(); i++) { var n = m.shader.GetPropertyName(i); var t = m.shader.GetPropertyType(i); if (n.StartsWith("unity_")) continue;
      sb.Append(n + "=" + (t == UnityEngine.Rendering.ShaderPropertyType.Texture ? (m.GetTexture(n) ? m.GetTexture(n).name : "-") : t == UnityEngine.Rendering.ShaderPropertyType.Color || t == UnityEngine.Rendering.ShaderPropertyType.Vector ? m.GetVector(n).ToString("F2") : m.GetFloat(n).ToString("F2")) + "; "); } }
  var n2 = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.sharedMaterials.Any(m => m && m.shader.name.Contains("glTF")));
  sb.Append(" | renderers glTF: " + n2);
  return sb.ToString().Replace("\"", "'"); } }
