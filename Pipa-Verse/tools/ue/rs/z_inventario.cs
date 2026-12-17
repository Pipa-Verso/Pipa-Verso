// 05/11/2026 agente Z (casas-suspeitas) — SÓ LEITURA. Inventário da hierarquia da ReeloCity para achar TODAS as casas,
// prédios e barracões: filhos de cada raiz/bairro (agrupados pelo prefixo do nome) com contagem e tamanho da caixa.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder(); var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    sb.AppendLine("cena=" + cena.path + " play=" + UnityEditor.EditorApplication.isPlaying);
    void Nivel(Transform t, int prof, int maxProf) {
      var grupos = new Dictionary<string, List<Transform>>();
      foreach (Transform c in t) { string k = Regex.Replace(c.name, @"[_ ]?\d+.*$", "").Trim(); if (k.Length == 0) k = c.name; if (!grupos.TryGetValue(k, out var l)) grupos[k] = l = new List<Transform>(); l.Add(c); }
      foreach (var kv in grupos.OrderBy(k => k.Key)) {
        var c0 = kv.Value[0]; var rr = c0.GetComponentsInChildren<MeshRenderer>(false); string tam = "";
        if (rr.Length > 0) { var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds); tam = $" caixa={b.size.x:F0}x{b.size.y:F0}x{b.size.z:F0} miny={b.min.y:F2}"; }
        sb.AppendLine(new string(' ', prof * 2) + kv.Key + (kv.Value.Count > 1 ? " ×" + kv.Value.Count : "") + " (ex " + c0.name + ", filhos " + c0.childCount + ", rend " + rr.Length + ")" + tam + (c0.gameObject.activeInHierarchy ? "" : " INATIVO"));
        if (prof < maxProf && kv.Value.Count <= 3) foreach (var c in kv.Value) Nivel(c, prof + 1, maxProf);
      }
    }
    foreach (var raiz in cena.GetRootGameObjects()) { sb.AppendLine("RAIZ " + raiz.name + " filhos=" + raiz.transform.childCount); if (raiz.name == "ReeloCityBairros" || raiz.name.StartsWith("Lojas")) Nivel(raiz.transform, 1, 3); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Z_casas/inventario.txt", sb.ToString());
    return "ok " + sb.Length;
  }
}
