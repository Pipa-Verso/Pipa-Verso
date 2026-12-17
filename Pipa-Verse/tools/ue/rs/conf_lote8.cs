// 20/10/2026: confere o lote 8 em Play (NPCs com EmpinarComoJogador, carretéis na mão, Digo)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var e = Object.FindObjectsByType<PipaVerse.EmpinarComoJogador>(FindObjectsSortMode.None);
  var c = Object.FindObjectsByType<PipaVerse.CarretelNaMao>(FindObjectsSortMode.None);
  var pm = Object.FindObjectsByType<PipaVerse.Demo.PersonagemMovel>(FindObjectsSortMode.None);
  return $"EmpinarComoJogador={e.Length} ativos={e.Count(x => x.isActiveAndEnabled)} | CarretelNaMao={c.Length} | PersonagemMovel={pm.Length}: " + string.Join(",", pm.Take(6).Select(p => p.name));
} }
