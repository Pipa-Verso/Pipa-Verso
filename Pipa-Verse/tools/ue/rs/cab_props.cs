using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
  var smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.sharedMaterials.Any(m => m != null && m.shader.name.Contains("MegaHair")));
  var m = smr.sharedMaterials.First(x => x != null && x.shader.name.Contains("MegaHair")); var sh = m.shader; var sb = new StringBuilder();
  sb.Append($"{m.name} q{m.renderQueue} passes {m.passCount}: "); for (int i = 0; i < m.passCount; i++) sb.Append(m.GetPassName(i) + "(" + m.GetShaderPassEnabled(m.GetPassName(i)) + ") ");
  sb.Append(" | kw " + string.Join(",", m.shaderKeywords) + " | ");
  for (int i = 0; i < sh.GetPropertyCount(); i++) { var n = sh.GetPropertyName(i); var t = sh.GetPropertyType(i);
    sb.Append(n + "=" + (t == UnityEngine.Rendering.ShaderPropertyType.Texture ? (m.GetTexture(n) ? m.GetTexture(n).name : "null") : t == UnityEngine.Rendering.ShaderPropertyType.Color || t == UnityEngine.Rendering.ShaderPropertyType.Vector ? m.GetVector(n).ToString("F2") : m.GetFloat(n).ToString("F2")) + "; "); }
  sb.Append(" | tags RenderType=" + m.GetTag("RenderType", false) + " Queue=" + m.GetTag("Queue", false));
  return sb.ToString().Replace("\"", "'"); } }
