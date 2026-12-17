// [20/10/2026 T5] Leitura: casas da Laje Nova de ponta-cabeça (up.y<0.5, escala negativa) — não grava nada
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("ReeloCityBairros"); var sb = new StringBuilder();
  var cn = raiz.transform.Find("CasasNovas");
  foreach (Transform grupo in cn) {
    int tot = 0, inv = 0, neg = 0;
    foreach (Transform t in grupo) {
      tot++;
      bool bad = t.up.y < 0.5f; var s = t.lossyScale; bool ng = s.x * s.y * s.z < 0;
      if (bad) inv++; if (ng) neg++;
      if ((bad || ng) && grupo.name.Contains("Laje")) sb.Append($"\n{grupo.name}/{t.name} eul={t.eulerAngles.x:F0},{t.eulerAngles.y:F0},{t.eulerAngles.z:F0} up.y={t.up.y:F2} sc={s}");
    }
    sb.Insert(0, $"[{grupo.name}] {tot} casas, invertidas {inv}, escala neg {neg}\n");
  }
  // qualquer outro objeto com renderer na caixa da Laje com up.y<0.5 (raiz do ramo invertido)
  var outros = new HashSet<Transform>();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    var p = r.bounds.center; if (p.x < -205 || p.x > 185 || p.z < 185 || p.z > 465) continue;
    if (r.transform.up.y >= 0.5f) continue;
    var t = r.transform; while (t.parent && t.parent.up.y < 0.5f) t = t.parent; outros.Add(t);
  }
  var lst = outros.Where(t => !t.GetComponentsInParent<Transform>().Any(a => a.name == "CasasNovas")).GroupBy(t => t.parent ? t.parent.name : "-").Select(g => g.Key + ":" + g.Count() + " ex " + g.First().name).Take(40);
  sb.Append("\nOUTROS raizes invertidas fora de CasasNovas na caixa: " + string.Join(" | ", lst));
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T5/medicao.txt", sb.ToString()); return "ok";
} }
