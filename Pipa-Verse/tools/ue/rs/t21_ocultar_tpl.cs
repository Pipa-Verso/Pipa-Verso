// 12/11/2026 t21 (Play, NÃO grava nada): desliga os renderers cujo caminho contém algum dos trechos do ARG (separados por |),
// só para ver no Play como fica sem eles (prévia antes de apagar na cena). Ao sair do Play tudo volta.
using UnityEngine; using System.Linq; using System.Text;
public static class Script {
  static string Cam(Transform t){ var s=t.name; while(t.parent!=null){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var trechos = "@ARG@".Split('|').Where(x => x.Length > 0).ToArray(); var sb = new StringBuilder(); int n = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var c = Cam(r.transform);
      if (!trechos.Any(t => c.Contains(t))) continue;
      r.enabled = false; n++; sb.Append(c.Length > 120 ? "…" + c.Substring(c.Length - 120) : c).Append(" ; ");
    }
    return n + " | " + sb;
  }
}
