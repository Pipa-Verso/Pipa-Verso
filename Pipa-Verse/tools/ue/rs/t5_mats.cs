// [20/10/2026 T5] Leitura: materiais das casas da Laje (quais slots, quantas casas por material)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas"); var sb = new StringBuilder();
  foreach (var g in new[]{"LajeNova","LajeNova_mais"}) {
    var gr = cn.Find(g); var cont = new Dictionary<string,int>();
    foreach (Transform t in gr) { var nm = System.Text.RegularExpressions.Regex.Replace(t.name, @"^Casa(Nova|Mais)_L(ajeNova|N)_\d+_", ""); cont[nm] = cont.TryGetValue(nm, out var c) ? c+1 : 1; }
    sb.Append($"\n[{g}] " + string.Join(", ", cont.OrderBy(k=>k.Key).Select(k=>k.Key+"x"+k.Value)));
  }
  // um exemplo de cada modelo: filhos, renderers, materiais
  foreach (var nm in new[]{"Vila_Casa1","Vila_Casa2","Vila_Casa3","Vila_Casa2_c3"}) {
    var t = cn.Find("LajeNova").Cast<Transform>().FirstOrDefault(x => x.name.EndsWith("_"+nm)); if (!t) continue;
    sb.Append($"\n== {t.name} rot {t.eulerAngles} static={t.gameObject.isStatic}");
    foreach (var r in t.GetComponentsInChildren<Renderer>(true)) sb.Append($"\n  {r.name}: " + string.Join(" | ", r.sharedMaterials.Select(m => m ? m.name + "(" + AssetDatabase.GetAssetPath(m).Replace("Assets/PipaVerse/Cenario/","") + ")" : "null")));
  }
  return sb.ToString();
} }
