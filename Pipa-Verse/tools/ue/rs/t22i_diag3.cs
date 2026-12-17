using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var s = new StringBuilder(); var raiz = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/Barbearia_Interior_T22");
  foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true).Where(m => m.name.StartsWith("Object_3.00")).Take(2)) {
    var lg = r.GetComponentInParent<LODGroup>(); s.Append(r.name + " enabled=" + r.enabled + " active=" + r.gameObject.activeInHierarchy + " sombra=" + r.shadowCastingMode + " lg=" + (lg ? lg.name + " size=" + lg.size + " lods=" + string.Join("/", lg.GetLODs().Select(l => l.screenRelativeTransitionHeight.ToString("F4") + ":" + string.Join("+", l.renderers.Select(x => x ? x.name : "null")))) : "-") + "\n");
    foreach (var m in r.sharedMaterials) { s.Append("  " + m.name + " shader=" + m.shader.name + " q=" + m.renderQueue + " kw=" + string.Join(",", m.shaderKeywords) + " base=" + (m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor").ToString() : "") + " tex=" + (m.HasProperty("baseColorTexture") && m.GetTexture("baseColorTexture") ? m.GetTexture("baseColorTexture").name : "-") + "\n");
      foreach (var p in new[] { "_SurfaceType", "_AlphaClip", "alphaCutoff", "_CullMode", "_Cull", "_BlendMode" }) if (m.HasProperty(p)) s.Append("   " + p + "=" + m.GetFloat(p)); s.Append("\n"); } }
  return s.ToString(); } }
