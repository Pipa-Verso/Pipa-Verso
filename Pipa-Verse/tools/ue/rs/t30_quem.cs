using UnityEngine; using System.Linq; using System.Text;
// 29/10 T30: SÓ LEITURA — colisores de OUTRAS unidades que caem dentro da caixa do prédio (para achar o que o mover_busca acusou)
public static class Script { static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() { var sb = new StringBuilder();
  foreach (var n in "@ARG@".Split('|')) { var u = GameObject.Find(n); if (!u) continue; var rs = u.GetComponentsInChildren<MeshRenderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var own = u.GetComponentsInChildren<Collider>(true).ToHashSet();
    var cs = Physics.OverlapBox(b.center, b.extents * 0.98f, Quaternion.identity, ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)), QueryTriggerInteraction.Ignore).Where(c => !own.Contains(c));
    sb.Append(u.name + ": " + string.Join(", ", cs.Select(c => Caminho(c.transform).Replace("ReeloCityBairros/", "") + (c is MeshCollider m ? (m.convex ? "[CVX]" : "[M]") : "[" + c.GetType().Name + "]")).Take(25)) + " ;; "); }
  return sb.ToString(); } }
