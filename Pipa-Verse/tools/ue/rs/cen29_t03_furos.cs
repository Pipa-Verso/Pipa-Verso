// 29/10/2026 (cenário T03): SÓ LEITURA — pontos da calçada do antigo obj5 onde o raio de cima não bate em nada (grade 1 cm)
using UnityEngine; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder(); var furos = new List<Vector2>();
    for (float x = 57.5f; x <= 70.5f; x += 0.01f) for (float z = 72.9f; z <= 74.2f; z += 0.01f)
      if (!Physics.Raycast(new Vector3(x, 2.5f, z), Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)) furos.Add(new Vector2(x, z));
    sb.AppendLine("furos (1 cm) = " + furos.Count);
    foreach (var g in furos.GroupBy(p => new Vector2Int(Mathf.FloorToInt(p.x * 4), Mathf.FloorToInt(p.y * 4))).OrderBy(g => g.Key.x).Take(40))
      sb.AppendLine($"  x {g.Min(p => p.x):F2}..{g.Max(p => p.x):F2} z {g.Min(p => p.y):F2}..{g.Max(p => p.y):F2} n={g.Count()}");
    // e o que tem embaixo, ignorando nada: grama?
    if (furos.Count > 0) { var p = furos[furos.Count / 2]; var hs = Physics.RaycastAll(new Vector3(p.x, 2.5f, p.y), Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore); sb.AppendLine("no meio: " + string.Join(",", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("F3")))); }
    return sb.ToString();
  }
}
