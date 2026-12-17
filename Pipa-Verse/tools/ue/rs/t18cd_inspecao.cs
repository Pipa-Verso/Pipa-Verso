// t18 (12/11/2026, agente t18 — casas bugando conforme a distância): SÓ LÊ a cena aberta. Para os LODGroups das casas
// (ReeloCityBairros/CasasNovas e o resto da ReeloCityBairros), conta por nível os shaders/materiais, procura material
// "metálico sem mapa" (Lit _Metallic>0,3 sem _MetallicGlossMap; glTF metallicFactor>0,3 sem textura), material só no LOD1+,
// malha de LOD1+ sem normal/tangente com material de normal map, e o modo de fade/crossfade dos LODGroups.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static float F(Material m, string p) => m.HasProperty(p) ? m.GetFloat(p) : -1;
  static Texture T(Material m, string p) => m.HasProperty(p) ? m.GetTexture(p) : null;
  public static string Run() {
    var sb = new StringBuilder();
    var raiz = GameObject.Find("ReeloCityBairros"); if (!raiz) return "sem ReeloCityBairros";
    var grupos = raiz.GetComponentsInChildren<LODGroup>(true);
    var shaders = new Dictionary<string, int>(); var fades = new Dictionary<string, int>();
    var suspeitos = new Dictionary<Material, string>(); var soLonge = new Dictionary<Material, int>(); var semTang = new Dictionary<string, int>();
    var metalPorNivel = new Dictionary<string, int>();
    foreach (var g in grupos) {
      fades[g.fadeMode + (g.animateCrossFading ? "+anim" : "")] = fades.TryGetValue(g.fadeMode + (g.animateCrossFading ? "+anim" : ""), out var nf) ? nf + 1 : 1;
      var lods = g.GetLODs(); var m0 = new HashSet<Material>();
      for (int i = 0; i < lods.Length; i++) foreach (var r in lods[i].renderers) { if (!r) continue;
        foreach (var m in r.sharedMaterials) { if (!m) continue; if (i == 0) m0.Add(m);
          var sh = m.shader ? m.shader.name : "null"; var k = "L" + i + " " + sh; shaders[k] = shaders.TryGetValue(k, out var n) ? n + 1 : 1;
          float met = F(m, "_Metallic"); if (met < 0) met = F(m, "metallicFactor"); float sm = F(m, "_Smoothness"); float ro = F(m, "roughnessFactor");
          bool mapa = T(m, "_MetallicGlossMap") || T(m, "metallicRoughnessTexture");
          if ((met > 0.3f && !mapa) || sm > 0.75f || (ro >= 0 && ro < 0.25f && !mapa)) { suspeitos[m] = $"{sh} met={met:0.##} smooth={sm:0.##} rough={ro:0.##} mapa={mapa} base={(T(m, "_BaseMap") ?? T(m, "baseColorTexture"))?.name}"; var kk = "L" + i; metalPorNivel[kk] = metalPorNivel.TryGetValue(kk, out var q) ? q + 1 : 1; }
          if (i > 0 && !m0.Contains(m)) soLonge[m] = soLonge.TryGetValue(m, out var s2) ? s2 + 1 : 1;
          if (i > 0 && (T(m, "_BumpMap") || T(m, "normalTexture"))) { var mf = r.GetComponent<MeshFilter>(); var me = mf ? mf.sharedMesh : null;
            if (me && (!me.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent) || !me.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))) { var kk = me.name; semTang[kk] = semTang.TryGetValue(kk, out var z) ? z + 1 : 1; } }
        } }
    }
    sb.AppendLine($"LODGroups em ReeloCityBairros: {grupos.Length}");
    sb.AppendLine("fade: " + string.Join(", ", fades.Select(x => x.Key + "=" + x.Value)));
    sb.AppendLine("shaders por nível:"); foreach (var x in shaders.OrderBy(x => x.Key)) sb.AppendLine("  " + x.Key + " = " + x.Value);
    sb.AppendLine("usos suspeitos por nível: " + string.Join(", ", metalPorNivel.Select(x => x.Key + "=" + x.Value)));
    sb.AppendLine($"materiais suspeitos (metal/liso): {suspeitos.Count}"); foreach (var x in suspeitos.Take(80)) sb.AppendLine("  " + AssetDatabase.GetAssetPath(x.Key) + " :: " + x.Key.name + " :: " + x.Value);
    sb.AppendLine($"materiais só no LOD1+: {soLonge.Count}"); foreach (var x in soLonge.Take(40)) sb.AppendLine("  " + x.Key.name + " (" + (x.Key.shader ? x.Key.shader.name : "") + ") x" + x.Value);
    sb.AppendLine($"malhas LOD1+ sem tangente/normal com normal map: {semTang.Count}"); foreach (var x in semTang.Take(40)) sb.AppendLine("  " + x.Key + " x" + x.Value);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/inspecao.txt", sb.ToString());
    return sb.Length > 3000 ? sb.ToString(0, 3000) : sb.ToString();
  }
}
