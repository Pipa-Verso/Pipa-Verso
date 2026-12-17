// 18/10/2026 (pedido do Eduardo: fotos de TODOS os lugares do mapa). Só leitura, fora do Play: árvore da cena até 3 níveis
// com contagem de filhos e caixa (tamanho) para decidir o que é "um lugar" (casa, prédio, praça).
using UnityEngine; using System.Linq; using System.Text; using System.Text.RegularExpressions;
public static class Script {
  static string Caixa(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return "sem render"; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return $"c=({b.center.x:F0},{b.center.y:F0},{b.center.z:F0}) t={b.size.x:F0}x{b.size.y:F0}x{b.size.z:F0} r={rs.Length}"; }
  public static string Run() {
    var sb = new StringBuilder();
    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) {
      sb.AppendLine($"[{r.name}] ativo={r.activeSelf} filhos={r.transform.childCount} {Caixa(r.transform)}");
      if (r.transform.childCount > 400 || !r.activeSelf) continue;
      foreach (Transform c in r.transform) {
        if (!c.gameObject.activeSelf) continue;
        sb.AppendLine($"  {c.name} filhos={c.childCount} {Caixa(c)}");
        if (c.childCount == 0) continue;
        var gr = c.Cast<Transform>().Where(x => x.gameObject.activeSelf).GroupBy(x => Regex.Replace(x.name, @"[_ .]?\(?\d+\)?$", ""));
        sb.AppendLine("     " + string.Join(" | ", gr.Select(g => g.Key + (g.Count() > 1 ? " x" + g.Count() : "")).Take(80)));
      }
    }
    var p = "D:/Pipa Verse/Pipa-Verse/tools/mapeamento/inventario.txt";
    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)); System.IO.File.WriteAllText(p, sb.ToString());
    return "ok " + sb.Length;
  }
}
