// [11/10/2026] Só leitura (funciona com qualquer versão do trânsito): quantos carros ativos parados e agrupamento.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var ms = PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(x => x != null && x.isActiveAndEnabled).ToList(); var p = ms.Where(m => m.v < 0.2f).ToList();
  var g = p.GroupBy(m => (Mathf.RoundToInt(m.pos.x / 40f) * 40, Mathf.RoundToInt(m.pos.z / 40f) * 40)).OrderByDescending(x => x.Count()).Take(4);
  return $"{ms.Count} ativos, {p.Count} parados :: " + string.Join("; ", g.Select(x => $"{x.Key}={x.Count()}")); } }
