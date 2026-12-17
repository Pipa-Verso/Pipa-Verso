using UnityEngine; using UnityEngine.Rendering.Universal; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var sb = new StringBuilder(); var cam = Camera.main; var cd = cam.GetComponent<UniversalAdditionalCameraData>();
  sb.Append($"câmera allowMSAA {cam.allowMSAA} AA {cd.antialiasing} renderer {cd.scriptableRenderer?.GetType().Name} | ");
  var m = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(x => x.shader != null && x.shader.name.Contains("MegaHair") && !x.name.EndsWith("_fosco"));
  if (m == null) return sb + "sem material de cabelo";
  var sh = m.shader; sb.Append($"{m.name} fila {m.renderQueue} | passes: ");
  for (int i = 0; i < sh.passCount; i++) sb.Append(sh.FindPassTagValue(i, new UnityEngine.Rendering.ShaderTagId("LightMode")).name + ",");
  sb.Append(" | keywords: " + string.Join(",", m.shaderKeywords));
  sb.Append(" | props: " + string.Join(",", Enumerable.Range(0, sh.GetPropertyCount()).Select(i => sh.GetPropertyName(i)).Where(n => !n.StartsWith("unity_")).Take(60)));
  foreach (var p in new[] { "_AlphaClipThreshold", "_Cutoff", "_AlphaToMask", "_Surface", "_ZWrite", "_AlphaClip", "_Blend", "_SrcBlend", "_DstBlend", "_QueueOffset", "_TransparentAlphaToMask" }) if (m.HasProperty(p)) sb.Append($" {p}={m.GetFloat(p)}");
  return sb.ToString(); } }
