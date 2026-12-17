// O12G — SÓ LÊ: para cada prédio novo (LP_*), o que está DENTRO da pegada dele (caixa do BoxCollider) além dele mesmo:
// colisores de outros objetos que cruzam a caixa (OverlapBox). Lista nome/caminho do outro objeto.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string Caminho(Transform t) { var s = t.name; int k = 0; while (t.parent != null && k++ < 3) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    Physics.SyncTransforms(); var sb = new System.Text.StringBuilder(); int n = 0, com = 0;
    foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      if (!bc.name.StartsWith("LP_")) continue; n++;
      var c = bc.transform.TransformPoint(bc.center); var meia = Vector3.Scale(bc.size * 0.5f, bc.transform.lossyScale) - new Vector3(0.15f, 0.3f, 0.15f);
      var hits = Physics.OverlapBox(c + Vector3.up * 0.3f, meia, bc.transform.rotation, ~0, QueryTriggerInteraction.Ignore)
        .Where(h => h != bc && !h.transform.IsChildOf(bc.transform)).ToList();
      var altos = hits.Where(h => h.bounds.max.y > bc.transform.position.y + 1.2f).Select(h => Caminho(h.transform) + $"[{h.GetType().Name} {h.bounds.size.x:F0}x{h.bounds.size.y:F0}x{h.bounds.size.z:F0}]").Distinct().Take(6).ToList();
      if (altos.Count > 0) { com++; sb.Append($"\n{bc.name}: {string.Join(" ; ", altos)}"); }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/sobreposicao.txt", sb.ToString());
    return $"prédios novos {n}; com algo dentro {com}";
  }
}
