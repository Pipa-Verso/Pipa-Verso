// 29/10/2026 (cenário T14): SÓ LEITURA — onde ficaram as 2 árvores afastadas em 21/10: chão debaixo, distância à guia e à parede, o que encosta no tronco
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var n in new[] { "ReeloCityBairros/Bairro_Centro/Palmeira_362", "ReeloCityBairros/Bairro_Centro/Arvore_278" }) { var g = GameObject.Find(n); var p = g.transform.position;
    sb.AppendLine("== " + g.name + " " + p.ToString("F2"));
    foreach (var d in new[] { Vector3.zero, Vector3.right * 0.3f, Vector3.left * 0.3f, Vector3.forward * 0.3f, Vector3.back * 0.3f }) {
      var hs = Physics.RaycastAll(p + d + Vector3.up * 0.6f, Vector3.down, 2f).Where(h => !h.collider.transform.IsChildOf(g.transform)).OrderBy(h => h.distance).ToArray();
      sb.Append(hs.Length > 0 ? $" chão{d}={hs[0].collider.name}@{hs[0].point.y:F3}" : " chão=nada"); }
    sb.AppendLine();
    // distâncias em 16 direções a 0,5 m de altura até o 1º colisor que não seja a própria árvore
    for (int k = 0; k < 16; k++) { float a = k * 22.5f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
      var hs = Physics.RaycastAll(p + Vector3.up * 0.5f, dir, 4f).Where(h => !h.collider.transform.IsChildOf(g.transform)).OrderBy(h => h.distance).ToArray();
      if (hs.Length > 0) sb.Append($" {k * 22.5f:F0}°:{hs[0].collider.name}@{hs[0].distance:F2}"); }
    sb.AppendLine();
    var mudas = Physics.OverlapCapsule(p + Vector3.up * 0.2f, p + Vector3.up * 2f, 0.25f).Where(c => !c.transform.IsChildOf(g.transform)).Select(c => c.name).Distinct();
    sb.AppendLine(" encostando no tronco (r 0,25): " + string.Join(", ", mudas)); }
  return sb.ToString(); } }
