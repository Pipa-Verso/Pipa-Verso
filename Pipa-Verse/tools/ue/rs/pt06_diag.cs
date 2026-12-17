// pt06 diag (06/12): só leitura — estrutura dos tipos duvidosos para o pedido "todos os postes e fios".
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using System.Linq; using System.Text; using System.IO;
public static class Script {
  static string C(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static Transform F(string caminho) { foreach (var r in SceneManager.GetActiveScene().GetRootGameObjects()) { if (caminho == r.name) return r.transform; if (caminho.StartsWith(r.name + "/")) { var t = r.transform.Find(caminho.Substring(r.name.Length + 1)); if (t) return t; } } return null; }
  static Bounds B(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(true); var b = new Bounds(t.position, Vector3.zero); bool p = true; foreach (var r in rs) { if (p) { b = r.bounds; p = false; } else b.Encapsulate(r.bounds); } return b; }
  public static string Run() {
    var sb = new StringBuilder();
    foreach (var c in new[] { "ReeloCityBairros/RedeEletrica", "ReeloCityBairros/RedeEletrica/RE_Linha_Transmissao", "ReeloCityBairros/RedeEletrica/RE_Subestacao", "ReeloCityBairros/Bairro_Vila/Vila_Fiacao", "ReeloCityBairros/Bairro_Praca/Hall_da_Fama/Hall_Exposicao", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento" }) {
      var t = F(c); if (!t) { sb.Append($"{c}: NAO ACHEI\n"); continue; }
      sb.Append($"{c}: {t.childCount} filhos, caixa {B(t).size}\n");
      var fams = t.Cast<Transform>().GroupBy(x => System.Text.RegularExpressions.Regex.Replace(x.name, @"\d+", "#")).Select(g => $"{g.Count()}x {g.Key}");
      sb.Append("   " + string.Join(" | ", fams.Take(40)) + "\n");
    }
    var sac = F("ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Sacola_Fio"); if (sac) { var b = B(sac); sb.Append($"Sacola_Fio caixa min {b.min} max {b.max}\n"); }
    var all = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
    var cf = all.Where(t => t.name.EndsWith("_CF_Fio")).ToList();
    sb.Append($"CF_Fio: {cf.Count}, prefab-instancia {cf.Count(t => PrefabUtility.IsPartOfPrefabInstance(t.gameObject))}, em LODGroup {cf.Count(t => t.GetComponentInParent<LODGroup>() != null)}, filhos {cf.Sum(t => t.childCount)}\n");
    var x = cf.FirstOrDefault(); if (x) { var lg = x.GetComponentInParent<LODGroup>(); sb.Append($"  ex {C(x)} lodgroup em {(lg ? C(lg.transform) : "-")} lods {(lg ? string.Join(";", lg.GetLODs().Select(l => l.renderers.Length + "r")) : "")}\n"); }
    foreach (var t in all.Where(t => t.name.Contains("Eletroduto") || t.name.StartsWith("Bandeirola_Fio") || t.name.StartsWith("T22_Poste") && t.parent.name == "T22_Novos"))
      sb.Append($"  {C(t)} prefab={PrefabUtility.IsPartOfPrefabInstance(t.gameObject)} caixa {B(t).size} filhos {t.childCount}\n");
    // prefabs das instâncias de poste/fio: de qual asset vêm
    var pref = all.Where(t => (t.name.StartsWith("Poste_RE_") || t.name.StartsWith("Fios_RE") || t.name.StartsWith("Ramal_RE") || t.name.StartsWith("Rabiola_") || t.name.StartsWith("Tenis_") || t.name.StartsWith("Cabos_LT")) && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) == false && PrefabUtility.IsPartOfPrefabInstance(t.gameObject))
      .Select(t => PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject)).Distinct().ToList();
    foreach (var g in pref) sb.Append($"  RAIZ PREFAB {C(g.transform)} <- {PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g)} filhos {g.transform.childCount}\n");
    File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes_todos/diag.txt", sb.ToString());
    return "ok";
  }
}
