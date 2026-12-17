using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var ag = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None);
  var lc = PipaVerse.LugaresCidade.Instancia; string ls = lc == null ? "sem lugares" : string.Join(", ", lc.lugares.GroupBy(l => l.tipo).Select(g => $"{g.Key} {g.Count()} (ocupados {g.Sum(l => l.ocupado)})"));
  return $"lugares: {ls} | agendas {ag.Length}: " + string.Join(", ", ag.GroupBy(a => a.Descricao.Split(' ')[0] + " " + a.Descricao.Split(' ')[1]).Select(g => g.Key + " x" + g.Count())); } }
