// Chão num ponto: todos os colisores no raio vertical + malhas visíveis cujo topo passa ali (sem colisor = só visual).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  var a = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/chao_ponto.txt").Trim().Split(' ');
  float x = float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture), z = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
  foreach (var dx in new[] { 0f, 2f, -2f }) { var hs = Physics.RaycastAll(new Vector3(x + dx, 60, z), Vector3.down, 120, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(4);
    sb.Append($"({x + dx},{z}) colisores: " + string.Join(", ", hs.Select(h => $"{h.collider.name}[{LayerMask.LayerToName(h.collider.gameObject.layer)}]@{h.point.y:F3}")) + " | "); }
  // malhas visíveis sem colisor cuja caixa cobre o ponto e com topo perto do chão
  var mr = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.min.x <= x && r.bounds.max.x >= x && r.bounds.min.z <= z && r.bounds.max.z >= z && r.bounds.max.y < 2f && r.bounds.max.y > -1f && r.bounds.size.y < 1.5f);
  sb.Append("malhas visíveis ali: " + string.Join(", ", mr.Take(12).Select(r => $"{r.name}{(r.GetComponent<Collider>() ? "" : "(SEM colisor)")} topo{r.bounds.max.y:F3}")));
  return sb.ToString(); } }
