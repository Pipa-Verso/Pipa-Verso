using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var all = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Renderer>(true);
  var s = "";
  foreach (var n in new[]{"tri_tijolo_ffffff_1_1_n","tri_terra_ffffff_1_1_n","tri_asfalto_8d8d8d_1_2.3333333333333335_s","LN_muro","terra"}) {
    var m = all.SelectMany(r => r.sharedMaterials).FirstOrDefault(x => x && x.name == n); if (!m) { s += n + " -\n"; continue; }
    var sh = m.shader; var props = Enumerable.Range(0, sh.GetPropertyCount()).Where(i => sh.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Texture).Select(i => sh.GetPropertyName(i) + "=" + (m.GetTexture(sh.GetPropertyName(i)) ? m.GetTexture(sh.GetPropertyName(i)).name : "-"));
    s += $"{n}: shader {sh.name} path {AssetDatabase.GetAssetPath(m)} | {string.Join(",", props)}\n";
  }
  // objetos com muro no nome
  var muros = all.Where(r => r.name.ToLower().Contains("muro")).GroupBy(r => string.Join("/", r.sharedMaterials.Where(x => x).Select(x => x.name))).OrderByDescending(g => g.Count()).Take(10);
  s += "MUROS: " + string.Join(" | ", muros.Select(g => g.Key + " x" + g.Count() + " ex " + g.First().name));
  return s;
} }
