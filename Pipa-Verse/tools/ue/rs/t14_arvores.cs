using UnityEngine; using System.Linq; using System.Text;
// T14: troncos (CapsuleCollider) a menos de 0,75 m de parede de prédio: a cápsula do jogador (0,64 m) entala no vão. Só lê.
public static class Script { public static string Run() {
  int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)); var sb = new StringBuilder(); int n = 0, k = 0;
  foreach (var cap in Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (!cap.enabled || cap.isTrigger) continue; n++;
    var b = cap.bounds; var c = new Vector3(b.center.x, b.min.y, b.center.z); float r = Mathf.Max(b.extents.x, b.extents.z);
    // anel em volta do tronco, na altura do corpo: o que está a menos de 0,75 m da casca do tronco?
    var perto = Physics.OverlapCapsule(c + Vector3.up * 0.5f, c + Vector3.up * 1.6f, r + 0.72f, mask, QueryTriggerInteraction.Ignore)
      .Where(o => o != cap && !(o is CapsuleCollider) && !o.transform.IsChildOf(cap.transform) && o.bounds.size.y > 2.0f && !o.name.StartsWith("Calcada") && !o.name.StartsWith("Chao") && !o.name.StartsWith("Rua") && !o.name.StartsWith("Asfalto")).ToArray();
    if (perto.Length > 0) { k++; sb.AppendLine($"{Caminho(cap.transform)}\t({c.x:F2};{c.y:F2};{c.z:F2}) r={r:F2}\t{string.Join(",", perto.Select(o => o.name).Distinct().Take(4))}"); }
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/troncos_colados.txt", sb.ToString());
  return $"capsulas={n} coladas={k}";
}
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
