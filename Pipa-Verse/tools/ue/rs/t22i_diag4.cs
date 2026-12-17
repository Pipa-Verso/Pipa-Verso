using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var s = new StringBuilder(); var raiz = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/Barbearia_Interior_T22");
  foreach (var m in raiz.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).Distinct().Where(m => m && (m.name.Contains("Vidro") || m.name.Contains("Listras") || m.name.Contains("Espelho") || m.renderQueue > 2500))) {
    s.Append(m.name + " shader=" + m.shader.name + " q=" + m.renderQueue + " kw=" + string.Join(",", m.shaderKeywords) + " rt=" + m.GetTag("RenderType", false) + " cor=" + (m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor").ToString() : "") + " tex=" + (m.HasProperty("baseColorTexture") && m.GetTexture("baseColorTexture") ? m.GetTexture("baseColorTexture").name : "-") + "\n"); }
  return s.ToString(); } }
