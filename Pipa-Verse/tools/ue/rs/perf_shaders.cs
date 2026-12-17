// 04/11/2026: os shaders mais usados aceitam o GPU Resident Drawer (DOTS_INSTANCING_ON) e o SRP Batcher?
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var n in new[]{"Shader Graphs/glTF-pbrMetallicRoughness","Universal Render Pipeline/Lit","PipaVerse/Triplanar","Shader Graphs/glTF-pbrMetallicRoughness-Clearcoat","PipaVerse/PlantaAquatica","Shader Graphs/MegaSkin_P"}) {
    var s = Shader.Find(n); if (s == null) { sb.AppendLine(n+": não achado"); continue; }
    var kw = s.keywordSpace.keywordNames;
    bool dots = kw.Contains("DOTS_INSTANCING_ON");
    var d = ShaderUtil.GetShaderData(s); var sub = d.ActiveSubshader; string passes = "";
    for (int i = 0; i < sub.PassCount; i++) { var p = sub.GetPass(i); passes += p.Name + " "; }
    sb.AppendLine($"{n}: DOTS {dots} | {AssetDatabase.GetAssetPath(s)} | passes {passes}");
  }
  // um material glTF da cidade: palavras-chave e se usa instancing
  var r = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(x => x.sharedMaterial != null && x.sharedMaterial.shader.name.Contains("glTF-pbr"));
  if (r != null) { var m = r.sharedMaterial; sb.AppendLine($"ex.: {r.name} mat {m.name} kw [{string.Join(",", m.shaderKeywords)}] instancing {m.enableInstancing} lod {(r.GetComponentInParent<LODGroup>() != null)} staticFlags {GameObjectUtility.GetStaticEditorFlags(r.gameObject)} light probe {r.lightProbeUsage} refl {r.reflectionProbeUsage}"); }
  return sb.ToString();
} }
